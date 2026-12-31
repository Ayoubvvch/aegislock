using System.Diagnostics;
using System.Text.Json;
using AegisLock.Core;
using Microsoft.Extensions.Hosting;

namespace AegisLock.Service;

public sealed class LockWorker : BackgroundService
{
    private readonly object _stateLock = new();
    private AegisConfig _config;
    private LockState _state;
    private bool _hmacValid = true;
    private int _policyTick;
    private int _minuteAccumSec;
    private int _scheduleTick;
    private int _snapshotTick;

    public string InstallRoot { get; }
    public string GuardExePath { get; }

    public LockWorker()
    {
        // Service lives in <InstallRoot>\service\AegisLock.Service.exe
        var svcDir = AppContext.BaseDirectory.TrimEnd('\\');
        InstallRoot = Directory.GetParent(svcDir)?.FullName ?? svcDir;
        GuardExePath = Path.Combine(InstallRoot, "guard", "AegisLock.Guard.exe");

        ConfigStore.HardenDataDirAcl();
        _config = ConfigStore.LoadConfig();
        (_state, _hmacValid) = ConfigStore.LoadStateVerified();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        ConfigStore.AppendAudit("info", "AegisLock SYSTEM Service started.");
        if (_state.Active)
        {
            // Reboot detected: TickCount64 reset below saved snapshot -> re-anchor monotonically
            // so BIOS/Windows clock jumps during reboot CANNOT bypass remaining focus time.
            if (_state.TotalSeconds > 0 && _state.LockedAtTick64 > 0 && Environment.TickCount64 < _state.LockedAtTick64)
            {
                _state.LockedAtTick64 = Environment.TickCount64;
                _state.LastHeartbeatUtc = DateTimeOffset.UtcNow;
                if (_state.CooldownUntilTick64 > 0)
                {
                    _state.CooldownUntilTick64 = 0; // fall back to wall-clock CooldownUntilUtc after reboot
                }
                ConfigStore.SaveState(_state);
                ConfigStore.AppendAudit("info", $"Reboot detected — re-anchored monotonic timer ({_state.RemainingSecondsAtSnapshot}s remaining).");
            }
            NativeMethods.ApplyProcessProtection(true);
            var prof = GetActiveProfile();
            PolicyEngine.ApplyPolicies(_config, prof);
            ConfigStore.AppendAudit("lock", $"Lock persisted across restart — Profile: {prof.Name}");
        }

        var pipeTask = Task.Run(() => new PipeServer(this).RunAsync(stoppingToken), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                Tick();
            }
            catch (Exception ex)
            {
                ConfigStore.AppendAudit("error", $"LockWorker tick error: {ex.Message}");
            }
            await Task.Delay(1200, stoppingToken);
        }

        NativeMethods.ApplyProcessProtection(false);
        await pipeTask;
    }

    private void Tick()
    {
        lock (_stateLock)
        {
            // Verify integrity of state periodically
            if (++_scheduleTick % 8 == 0)
            {
                var (_, ok) = ConfigStore.LoadStateVerified();
                _hmacValid = ok;
            }

            // Check recurring schedules when currently unlocked
            if (!_state.Active && _config.Schedules.Count > 0 && (_scheduleTick % 8 == 0))
            {
                var activeSched = ScheduleEvaluator.GetActiveSchedule(_config.Schedules, DateTime.Now);
                if (activeSched is not null)
                {
                    int remSec = ScheduleEvaluator.RemainingSecondsInSchedule(activeSched, DateTime.Now);
                    ActivateLockInternal(Math.Max(1, (int)Math.Ceiling(remSec / 60.0)), activeSched.ProfileId, "schedule", activeSched.Id);
                }
            }

            if (!_state.Active)
                return;

            // Timer expiration check (with monotonic anti-clock-skew protection!)
            long remaining = ComputeRemainingSeconds(_state);
            if (_state.TotalSeconds > 0 && remaining <= 0)
            {
                DeactivateLockInternal("timer_expired");
                return;
            }

            // Re-enforce registry policies every ~12s
            if (++_policyTick % 10 == 1)
            {
                PolicyEngine.ApplyPolicies(_config, GetActiveProfile());
            }

            // Persist monotonic remaining-time snapshot every ~15s (survives reboot + clock-skew attacks)
            if (_state.TotalSeconds > 0 && ++_snapshotTick % 12 == 0)
            {
                _state.RemainingSecondsAtSnapshot = remaining;
                _state.LockedAtTick64 = Environment.TickCount64;
                _state.LastHeartbeatUtc = DateTimeOffset.UtcNow;
                ConfigStore.SaveState(_state);
            }

            // Track focus minutes
            _minuteAccumSec++;
            if (_minuteAccumSec >= 50) // 50 ticks * 1.2s = 60s
            {
                _minuteAccumSec = 0;
                ConfigStore.AddFocusMinutes(1);
            }

            // Kill hard-blocked Session >= 1 processes directly as SYSTEM (never touches Session 0!)
            EnforceBlockedProcessesAsSystem();

            // Keep Session 1 Guard HUD alive
            EnsureGuardRunningInUserSession();
        }
    }

    private void EnforceBlockedProcessesAsSystem()
    {
        var hardBlocked = ProcessFilter.BuildActiveHardBlockSet(_config);
        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                if (proc.SessionId < 1) continue; // NEVER touch Session 0 (sshd, Tailscale, services)!
                string name = proc.ProcessName.ToLowerInvariant() + ".exe";
                if (!hardBlocked.Contains(name)) continue;

                // Respect explicitly whitelisted Edge/Brave if configured
                if ((name == "msedge.exe" && _config.Browsers.Edge && _config.AllowedApps.Any(a => Path.GetFileName(a).Equals("msedge.exe", StringComparison.OrdinalIgnoreCase)))
                    || (name == "brave.exe" && _config.Browsers.Brave && _config.AllowedApps.Any(a => Path.GetFileName(a).Equals("brave.exe", StringComparison.OrdinalIgnoreCase))))
                    continue;

                proc.Kill(entireProcessTree: false);
                ConfigStore.IncrementBlocked(1);
                ConfigStore.AppendAudit("block", $"SYSTEM terminated blocked process {name} (PID {proc.Id}) in Session {proc.SessionId}");
            }
            catch { }
            finally
            {
                proc.Dispose();
            }
        }
    }

    private void EnsureGuardRunningInUserSession()
    {
        if (!File.Exists(GuardExePath)) return;
        uint consoleSession = NativeMethods.WTSGetActiveConsoleSessionId();
        if (consoleSession == 0xFFFFFFFF || consoleSession == 0) return;

        bool alive = Process.GetProcessesByName("AegisLock.Guard").Any(p =>
        {
            try { return p.SessionId == consoleSession; }
            catch { return false; }
            finally { p.Dispose(); }
        });

        if (!alive)
        {
            bool started = NativeMethods.LaunchInActiveUserSession(GuardExePath, "", Path.GetDirectoryName(GuardExePath)!);
            if (started)
                ConfigStore.AppendAudit("info", $"Launched AegisLock.Guard in Session {consoleSession}");
        }
    }

    public FocusProfile GetActiveProfile()
    {
        var targetId = !string.IsNullOrEmpty(_state.ActiveProfileId) && _state.Active
            ? _state.ActiveProfileId
            : _config.ActiveProfileId;
        return _config.Profiles.FirstOrDefault(p => p.Id == targetId)
            ?? _config.Profiles.FirstOrDefault()
            ?? ConfigStore.CreateDefaultConfig().Profiles[0];
    }

    public long ComputeRemainingSeconds(LockState s)
    {
        if (!s.Active || s.TotalSeconds <= 0) return 0;

        long wallRem = s.EndsAtUtc.HasValue
            ? (long)Math.Max(0, (s.EndsAtUtc.Value - DateTimeOffset.UtcNow).TotalSeconds)
            : 0;

        if (_config.Hardening.ClockTamperProtection && s.LockedAtTick64 > 0)
        {
            if (Environment.TickCount64 >= s.LockedAtTick64)
            {
                long elapsedMonoSec = (Environment.TickCount64 - s.LockedAtTick64) / 1000L;
                long monoRem = Math.Max(0, s.RemainingSecondsAtSnapshot - elapsedMonoSec);
                // Take the LARGER remaining time so moving Windows clock forward CANNOT unlock early!
                return Math.Max(wallRem, monoRem);
            }
            // TickCount64 wrapped/rebooted before re-anchor: never prematurely drop below snapshot
            return Math.Max(wallRem, s.RemainingSecondsAtSnapshot);
        }

        return wallRem;
    }

    public int ComputeCooldownRemainingSeconds(LockState s)
    {
        int wallCd = 0;
        if (s.CooldownUntilUtc.HasValue && s.CooldownUntilUtc.Value > DateTimeOffset.UtcNow)
            wallCd = (int)Math.Ceiling((s.CooldownUntilUtc.Value - DateTimeOffset.UtcNow).TotalSeconds);

        int monoCd = 0;
        if (_config.Hardening.ClockTamperProtection && s.CooldownUntilTick64 > 0 && Environment.TickCount64 < s.CooldownUntilTick64)
            monoCd = (int)Math.Ceiling((s.CooldownUntilTick64 - Environment.TickCount64) / 1000.0);

        return Math.Max(wallCd, monoCd);
    }

    public IpcResponse HandleCommand(IpcRequest req, bool isPrivilegedCaller = false)
    {
        lock (_stateLock)
        {
            switch (req.Command)
            {
                case "get_state":
                {
                    var stats = ConfigStore.LoadStats();
                    var activeProfile = GetActiveProfile();
                    var logs = ConfigStore.ReadRecentAudit(60).Select(l => new
                    {
                        ts = l.TimestampUtc.ToLocalTime().ToString("HH:mm:ss"),
                        type = l.Type,
                        msg = l.Message
                    }).ToList();

                    var dto = new
                    {
                        version = "1.0.3",
                        language = _config.Language,
                        serviceConnected = true,
                        serviceStatus = "Running (SYSTEM)",
                        guardStatus = Process.GetProcessesByName("AegisLock.Guard").Length > 0 ? "Active (Session 1)" : "Standby",
                        hmacValid = _hmacValid,
                        selectedDurationMinutes = _config.SelectedDurationMinutes,
                        activeProfileId = _config.ActiveProfileId,
                        hasPassword = _config.HasPassword,
                        unlockMode = _config.UnlockMode,
                        browsers = _config.Browsers,
                        hardening = _config.Hardening,
                        profiles = _config.Profiles,
                        bundles = ServiceBundles.All,
                        allowedApps = _config.AllowedApps,
                        allowedPrefixes = _config.AllowedPrefixes,
                        hardBlockedNames = ProcessFilter.BuildActiveHardBlockSet(_config).OrderBy(x => x).ToList(),
                        schedules = _config.Schedules,
                        lockState = new
                        {
                            active = _state.Active,
                            remainingSeconds = ComputeRemainingSeconds(_state),
                            totalSeconds = _state.TotalSeconds,
                            blockedToday = stats.BlockedToday,
                            profileName = activeProfile.Name,
                            unlockMode = _state.Active ? _state.UnlockMode : _config.UnlockMode,
                            cooldownUntilUtc = _state.CooldownUntilUtc
                        },
                        stats = new
                        {
                            focusMinutesToday = stats.FocusMinutesToday,
                            streakDays = stats.StreakDays,
                            blockedToday = stats.BlockedToday,
                            last7Days = stats.History.Select(h => new { day = h.Day, minutes = h.Minutes }).ToList()
                        },
                        logs
                    };
                    return new IpcResponse { Ok = true, JsonData = JsonSerializer.Serialize(dto, ConfigStore.CompactJsonOpts) };
                }

                case "lock":
                {
                    if (_state.Active)
                        return new IpcResponse { Ok = false, Message = "Focus Shield is already active — cannot shorten or overwrite an active lock." };

                    var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(req.JsonPayload) ? "{}" : req.JsonPayload);
                    int mins = doc.RootElement.TryGetProperty("durationMinutes", out var dm) ? dm.GetInt32() : _config.SelectedDurationMinutes;
                    string? pid = doc.RootElement.TryGetProperty("profileId", out var pp) ? pp.GetString() : _config.ActiveProfileId;
                    ActivateLockInternal(mins, pid ?? _config.ActiveProfileId, "user_app", null);
                    return new IpcResponse { Ok = true, Message = "Focus Shield engaged." };
                }

                case "prepare_unlock":
                {
                    if (!_state.Active)
                        return new IpcResponse { Ok = false, Message = "Lock is not active." };

                    int cdRem = ComputeCooldownRemainingSeconds(_state);

                    var mode = _state.UnlockMode;
                    if (mode == "limits" || mode == "typing")
                    {
                        if (string.IsNullOrWhiteSpace(_state.ActiveChallengePrompt) || string.IsNullOrWhiteSpace(_state.ActiveChallengeAnswerHash))
                        {
                            int reqCount = mode == "limits" ? Math.Clamp(_config.Hardening.LimitsRequiredCount, 1, 5) : 1;
                            var gen = mode == "typing"
                                ? LimitsChallengeGenerator.GenerateTypingChallenge()
                                : LimitsChallengeGenerator.GenerateMultiLimit(reqCount, _config.Hardening.LimitsDifficulty);
                            var (salt, hash) = CryptoHelper.HashSecret(CryptoHelper.NormalizeAnswer(gen.Answer), 100_000);
                            _state.ActiveChallengeId = Guid.NewGuid().ToString("N")[..8];
                            _state.ActiveChallengePrompt = gen.Prompt;
                            _state.ActiveChallengeSalt = salt;
                            _state.ActiveChallengeAnswerHash = hash;
                            _state.ActiveChallengeCount = reqCount;
                            ConfigStore.SaveState(_state);
                        }
                    }

                    var payload = new ChallengePayload
                    {
                        Id = _state.ActiveChallengeId,
                        Mode = mode,
                        Prompt = mode switch
                        {
                            "timer" => "Frozen Timer Mode is active. Unlock is locked until countdown reaches 00:00:00.",
                            "password" => "Enter your master password to unlock AegisLock.",
                            _ => _state.ActiveChallengePrompt
                        },
                        CooldownSecondsRemaining = cdRem,
                        FailedAttempts = _state.FailedAttempts,
                        RequiredCount = mode == "limits" ? Math.Max(1, _state.ActiveChallengeCount) : 1,
                        RemainingSeconds = ComputeRemainingSeconds(_state)
                    };
                    return new IpcResponse { Ok = true, JsonData = JsonSerializer.Serialize(payload, ConfigStore.CompactJsonOpts) };
                }

                case "verify_unlock":
                {
                    if (!_state.Active)
                        return new IpcResponse { Ok = true, Message = "Already unlocked." };

                    int cdNow = ComputeCooldownRemainingSeconds(_state);
                    var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(req.JsonPayload) ? "{}" : req.JsonPayload);
                    string answer = doc.RootElement.TryGetProperty("answer", out var a) ? (a.GetString() ?? "") : "";
                    bool emergency = doc.RootElement.TryGetProperty("emergency", out var em) && em.GetBoolean();

                    if (emergency)
                    {
                        if (!isPrivilegedCaller)
                        {
                            ConfigStore.AppendAudit("warn", "DENIED unauthorized emergency unlock IPC request (caller is not elevated Admin/SYSTEM).");
                            return new IpcResponse { Ok = false, Message = "Emergency unlock denied: requires elevated Administrator or SYSTEM privileges." };
                        }
                        DeactivateLockInternal("cli_emergency");
                        return new IpcResponse { Ok = true, Message = "Emergency unlock completed." };
                    }

                    if (cdNow > 0)
                        return new IpcResponse { Ok = false, Message = $"Cooldown active — wait {cdNow}s." };

                    bool ok = _state.UnlockMode switch
                    {
                        "timer" => _state.TotalSeconds > 0 && ComputeRemainingSeconds(_state) <= 0,
                        "password" => _config.HasPassword && CryptoHelper.VerifySecret(answer, _config.PasswordSaltHex, _config.PasswordHashHex, _config.Pbkdf2Iterations),
                        "typing" => !string.IsNullOrEmpty(_state.ActiveChallengeAnswerHash)
                            && CryptoHelper.VerifySecret(CryptoHelper.NormalizeAnswer(answer), _state.ActiveChallengeSalt, _state.ActiveChallengeAnswerHash, 100_000),
                        _ => !string.IsNullOrEmpty(_state.ActiveChallengeAnswerHash)
                            && CryptoHelper.VerifySecret(CryptoHelper.NormalizeAnswer(answer), _state.ActiveChallengeSalt, _state.ActiveChallengeAnswerHash, 100_000),
                    };

                    if (ok)
                    {
                        DeactivateLockInternal(_state.UnlockMode);
                        return new IpcResponse { Ok = true, Message = "Verified! Shield unlocked and policies restored." };
                    }

                    _state.FailedAttempts++;
                    int waitSec = LimitsChallengeGenerator.ComputeCooldownSeconds(_state.FailedAttempts, _config.Hardening.ExponentialCooldown);
                    _state.CooldownUntilUtc = DateTimeOffset.UtcNow.AddSeconds(waitSec);
                    _state.CooldownUntilTick64 = Environment.TickCount64 + waitSec * 1000L;
                    // Rotate limits challenge on wrong guess to defeat brute force
                    if (_state.UnlockMode == "limits")
                    {
                        _state.ActiveChallengePrompt = "";
                        _state.ActiveChallengeAnswerHash = "";
                    }
                    ConfigStore.SaveState(_state);
                    ConfigStore.AppendAudit("warn", $"Wrong unlock attempt #{_state.FailedAttempts} ({_state.UnlockMode}); cooldown={waitSec}s");
                    return new IpcResponse { Ok = false, Message = $"Incorrect answer (attempt #{_state.FailedAttempts}). Cooldown: {waitSec}s." };
                }

                case "update_config":
                {
                    if (_state.Active)
                        return new IpcResponse { Ok = false, Message = "Configuration is frozen while Focus Shield is active." };

                    var newCfg = JsonSerializer.Deserialize<AegisConfig>(req.JsonPayload, ConfigStore.JsonOpts);
                    if (newCfg is null)
                        return new IpcResponse { Ok = false, Message = "Invalid configuration payload." };

                    // Clamp & sanitize challenge rigor parameters
                    newCfg.Hardening.LimitsRequiredCount = Math.Clamp(newCfg.Hardening.LimitsRequiredCount, 1, 5);
                    newCfg.Hardening.LimitsDifficulty = (newCfg.Hardening.LimitsDifficulty ?? "hard").ToLowerInvariant() switch
                    {
                        "standard" => "standard",
                        "brutal" => "brutal",
                        _ => "hard"
                    };

                    // Preserve password hash if omitted by UI update
                    if (string.IsNullOrWhiteSpace(newCfg.PasswordHashHex) && _config.HasPassword)
                    {
                        newCfg.PasswordHashHex = _config.PasswordHashHex;
                        newCfg.PasswordSaltHex = _config.PasswordSaltHex;
                        newCfg.Pbkdf2Iterations = _config.Pbkdf2Iterations;
                    }
                    _config = newCfg;
                    ConfigStore.SaveConfig(_config);
                    return new IpcResponse { Ok = true, Message = "Settings saved." };
                }

                case "set_password":
                {
                    if (_state.Active)
                        return new IpcResponse { Ok = false, Message = "Cannot change password while locked." };

                    var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(req.JsonPayload) ? "{}" : req.JsonPayload);
                    string pwd = doc.RootElement.TryGetProperty("password", out var p) ? (p.GetString() ?? "") : "";
                    if (pwd.Length < 6)
                        return new IpcResponse { Ok = false, Message = "Password must be at least 6 characters." };

                    var (salt, hash) = CryptoHelper.HashSecret(pwd);
                    _config.PasswordSaltHex = salt;
                    _config.PasswordHashHex = hash;
                    _config.Pbkdf2Iterations = CryptoHelper.DefaultIterations;
                    ConfigStore.SaveConfig(_config);
                    ConfigStore.AppendAudit("config", "Master password updated (PBKDF2-HMAC-SHA256, 210k iterations).");
                    return new IpcResponse { Ok = true, Message = "Master password updated securely." };
                }

                case "report_blocked":
                {
                    var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(req.JsonPayload) ? "{}" : req.JsonPayload);
                    string app = doc.RootElement.TryGetProperty("app", out var a) ? (a.GetString() ?? "unknown") : "unknown";
                    ConfigStore.IncrementBlocked(1);
                    ConfigStore.AppendAudit("block", $"Guard blocked window/app: {app}");
                    return new IpcResponse { Ok = true };
                }

                case "status":
                    return new IpcResponse
                    {
                        Ok = true,
                        JsonData = JsonSerializer.Serialize(new
                        {
                            active = _state.Active,
                            remainingSeconds = ComputeRemainingSeconds(_state),
                            profile = GetActiveProfile().Name,
                            unlockMode = _state.UnlockMode,
                            hmacValid = _hmacValid,
                            preventUninstallWhileLocked = _config.Hardening.PreventUninstallWhileLocked
                        }, ConfigStore.CompactJsonOpts)
                    };

                default:
                    return new IpcResponse { Ok = false, Message = $"Unknown command: {req.Command}" };
            }
        }
    }

    private void ActivateLockInternal(int durationMinutes, string profileId, string lockedBy, string? scheduleId)
    {
        var profile = _config.Profiles.FirstOrDefault(p => p.Id == profileId)
            ?? _config.Profiles.FirstOrDefault()
            ?? ConfigStore.CreateDefaultConfig().Profiles[0];

        int totalSec = durationMinutes > 0 ? durationMinutes * 60 : 0;
        var nowUtc = DateTimeOffset.UtcNow;

        _state = new LockState
        {
            Active = true,
            ActiveProfileId = profile.Id,
            ActiveProfileName = profile.Name,
            UnlockMode = _config.UnlockMode == "password" && !_config.HasPassword ? "limits" : _config.UnlockMode,
            LockedAtUtc = nowUtc,
            EndsAtUtc = totalSec > 0 ? nowUtc.AddSeconds(totalSec) : null,
            TotalSeconds = totalSec,
            LockedAtTick64 = Environment.TickCount64,
            RemainingSecondsAtSnapshot = totalSec,
            LastHeartbeatUtc = nowUtc,
            LockedBy = lockedBy,
            ScheduleId = scheduleId,
            FailedAttempts = 0,
            CooldownUntilUtc = null,
            CooldownUntilTick64 = 0,
            ActiveChallengeCount = Math.Clamp(_config.Hardening.LimitsRequiredCount, 1, 5),
        };

        ConfigStore.SaveState(_state);
        NativeMethods.ApplyProcessProtection(true);
        PolicyEngine.ApplyPolicies(_config, profile);
        RestartProtectedBrowsersCleanly();
        var domainCount = ServiceBundles.ExpandDomains(profile).Count;
        ConfigStore.AppendAudit("lock", $"Lock engaged by {lockedBy} — Profile: {profile.Name} ({domainCount} domains, {(totalSec > 0 ? durationMinutes + "m" : "open")})");
        EnsureGuardRunningInUserSession();
    }

    private void DeactivateLockInternal(string unlockedBy)
    {
        _state.Active = false;
        _state.UnlockedAtUtc = DateTimeOffset.UtcNow;
        _state.UnlockedBy = unlockedBy;
        _state.ActiveChallengePrompt = "";
        _state.ActiveChallengeAnswerHash = "";
        _state.ActiveChallengeSalt = "";
        _state.CooldownUntilUtc = null;
        _state.CooldownUntilTick64 = 0;
        ConfigStore.SaveState(_state);
        NativeMethods.ApplyProcessProtection(false);
        PolicyEngine.RestorePolicies();
        ConfigStore.AppendAudit("unlock", $"Shield unlocked by={unlockedBy}; all browser & system policies restored.");
    }

    private void RestartProtectedBrowsersCleanly()
    {
        var names = new List<string>();
        if (_config.Browsers.Chrome) names.Add("chrome");
        if (_config.Browsers.Edge) names.Add("msedge");
        if (_config.Browsers.Brave) names.Add("brave");

        foreach (var n in names)
        {
            foreach (var p in Process.GetProcessesByName(n))
            {
                try
                {
                    if (p.SessionId < 1) continue;
                    p.CloseMainWindow();
                    if (!p.WaitForExit(1200))
                        p.Kill(false);
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
    }
}
