using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace AegisLock.Core;

public static class ConfigStore
{
    public static readonly string BaseDir = @"C:\ProgramData\AegisLock";
    public static readonly string ConfigPath = Path.Combine(BaseDir, "config.json");
    public static readonly string StatePath = Path.Combine(BaseDir, "state.json");
    public static readonly string StateShadowPath = Path.Combine(BaseDir, ".state_shadow.json");
    public static readonly string StatsPath = Path.Combine(BaseDir, "stats.json");
    public static readonly string BackupPath = Path.Combine(BaseDir, "backup_policies.json");
    public static readonly string AuditPath = Path.Combine(BaseDir, "audit.jsonl");
    public static readonly string HmacKeyPath = Path.Combine(BaseDir, ".hmac_key");

    public static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Single-line compact JSON options for line-delimited IPC frames and JSONL logs.</summary>
    public static readonly JsonSerializerOptions CompactJsonOpts = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    private static readonly object FileLock = new();

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(BaseDir);
    }

    public static void HardenDataDirAcl()
    {
        try
        {
            EnsureDirectories();
            var di = new DirectoryInfo(BaseDir);
            var ds = new DirectorySecurity();
            ds.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            ds.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));
            ds.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                FileSystemRights.ReadAndExecute,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));
            ds.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                FileSystemRights.ReadAndExecute,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));
            di.SetAccessControl(ds);

            // Re-apply inheritance to existing non-secret files so stale Admin write ACEs from older versions are removed.
            foreach (var file in Directory.GetFiles(BaseDir))
            {
                if (string.Equals(Path.GetFileName(file), ".hmac_key", StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    var fi = new FileInfo(file);
                    var fs = fi.GetAccessControl();
                    fs.SetAccessRuleProtection(isProtected: false, preserveInheritance: false);
                    foreach (FileSystemAccessRule rule in fs.GetAccessRules(includeExplicit: true, includeInherited: false, typeof(SecurityIdentifier)))
                        fs.RemoveAccessRuleSpecific(rule);
                    fi.SetAccessControl(fs);
                }
                catch { }
            }

            HardenHmacKeyAcl();
        }
        catch { }
    }

    public static void HardenHmacKeyAcl()
    {
        try
        {
            if (!File.Exists(HmacKeyPath)) return;
            var fi = new FileInfo(HmacKeyPath);
            var fs = new FileSecurity();
            fs.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            fs.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                FileSystemRights.FullControl, AccessControlType.Allow));
            fi.SetAccessControl(fs);
        }
        catch { }
    }

    public static bool TryReadHmacKey(out byte[]? key, out bool denied)
    {
        key = null;
        denied = false;
        if (!File.Exists(HmacKeyPath)) return false;
        try
        {
            var hex = File.ReadAllText(HmacKeyPath).Trim();
            var bytes = Convert.FromHexString(hex);
            if (bytes.Length >= 32)
            {
                key = bytes;
                return true;
            }
        }
        catch (UnauthorizedAccessException)
        {
            denied = true;
        }
        catch { }
        return false;
    }

    public static byte[] GetOrCreateHmacKey()
    {
        EnsureDirectories();
        if (TryReadHmacKey(out var existing, out var denied) && existing is not null)
            return existing;
        if (denied)
            throw new UnauthorizedAccessException("HMAC signing key is restricted to NT AUTHORITY\\SYSTEM.");

        var key = RandomNumberGenerator.GetBytes(32);
        try
        {
            AtomicWriteText(HmacKeyPath, Convert.ToHexString(key));
            HardenHmacKeyAcl();
        }
        catch { }
        return key;
    }

    public static AegisConfig CreateDefaultConfig()
    {
        var discoveredApps = DiscoverDefaultStudyApps();
        var discoveredPrefixes = new List<string>
        {
            @"C:\Program Files (x86)\Foxit Software\Foxit PDF Editor\",
        };
        TryAddUserSubdirPrefix(discoveredPrefixes, @"AppData\Local\Google\Gemini\");
        TryAddUserSubdirPrefix(discoveredPrefixes, @"AppData\Local\Programs\Obsidian\");

        return new AegisConfig
        {
            SchemaVersion = 1,
            Language = "en",
            ActiveProfileId = "study-ai-yt",
            SelectedDurationMinutes = 90,
            UnlockMode = "limits",
            Browsers = new BrowserTargets { Chrome = true, Edge = true, Brave = true },
            Hardening = new HardeningSettings(),
            Profiles = new List<FocusProfile>
            {
                new()
                {
                    Id = "study-ai-yt",
                    Name = "Study + AI + YouTube",
                    Description = "Full study mode with Gemini, AI Studio, YouTube lectures & custom portal.",
                    DefaultDurationMinutes = 90,
                    EnabledBundles = new() { "gemini", "google-core", "youtube" },
                    CustomDomains = new() { "ayoub314.vercel.app" }
                },
                new()
                {
                    Id = "pure-exam",
                    Name = "Pure Exam Mode",
                    Description = "Strict lockdown without YouTube — only Gemini AI & course site allowed.",
                    DefaultDurationMinutes = 120,
                    EnabledBundles = new() { "gemini", "google-core" },
                    CustomDomains = new() { "ayoub314.vercel.app" }
                },
                new()
                {
                    Id = "deep-coding",
                    Name = "Deep Coding",
                    Description = "AI Studio + GitHub + Stack Overflow docs.",
                    DefaultDurationMinutes = 120,
                    EnabledBundles = new() { "gemini", "google-core", "github", "stackoverflow" },
                    CustomDomains = new()
                },
            },
            AllowedApps = discoveredApps,
            AllowedPrefixes = discoveredPrefixes,
            Schedules = new(),
        };
    }

    private static List<string> DiscoverDefaultStudyApps()
    {
        var list = new List<string>
        {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Foxit Software\Foxit PDF Editor\FoxitPDFEditor.exe",
        };
        try
        {
            if (Directory.Exists(@"C:\Users"))
            {
                foreach (var udir in Directory.GetDirectories(@"C:\Users"))
                {
                    foreach (var rel in new[] { @"AppData\Local\Google\Gemini\Gemini.exe", @"AppData\Local\Programs\Obsidian\Obsidian.exe" })
                    {
                        var candidate = Path.Combine(udir, rel);
                        if (File.Exists(candidate) && !list.Contains(candidate, StringComparer.OrdinalIgnoreCase))
                            list.Add(candidate);
                    }
                }
            }
        }
        catch { }
        return list;
    }

    private static void TryAddUserSubdirPrefix(List<string> list, string rel)
    {
        try
        {
            if (!Directory.Exists(@"C:\Users")) return;
            foreach (var udir in Directory.GetDirectories(@"C:\Users"))
            {
                var dir = Path.Combine(udir, rel);
                if (Directory.Exists(dir) && !list.Contains(dir, StringComparer.OrdinalIgnoreCase))
                    list.Add(dir);
            }
        }
        catch { }
    }

    public static AegisConfig LoadConfig()
    {
        lock (FileLock)
        {
            EnsureDirectories();
            if (!File.Exists(ConfigPath))
            {
                var def = CreateDefaultConfig();
                SaveConfig(def);
                return def;
            }
            try
            {
                var raw = File.ReadAllText(ConfigPath, Encoding.UTF8);
                var cfg = JsonSerializer.Deserialize<AegisConfig>(raw, JsonOpts);
                if (cfg is null) return CreateDefaultConfig();
                if (cfg.Profiles.Count == 0)
                    cfg.Profiles = CreateDefaultConfig().Profiles;
                if (!cfg.Profiles.Any(p => p.Id == cfg.ActiveProfileId))
                    cfg.ActiveProfileId = cfg.Profiles[0].Id;
                return cfg;
            }
            catch
            {
                return CreateDefaultConfig();
            }
        }
    }

    public static void SaveConfig(AegisConfig cfg)
    {
        lock (FileLock)
        {
            EnsureDirectories();
            AtomicWriteText(ConfigPath, JsonSerializer.Serialize(cfg, JsonOpts));
        }
    }

    public static (LockState State, bool HmacValid) LoadStateVerified()
    {
        lock (FileLock)
        {
            EnsureDirectories();
            if (!TryReadHmacKey(out var key, out var keyDenied))
            {
                if (keyDenied)
                {
                    // Non-SYSTEM caller cannot read the SYSTEM-only HMAC key; read payload for display
                    // without falsely treating the lock as inactive or overwriting the key.
                    var unverified = TryReadStatePayloadUnverified(StatePath) ?? TryReadStatePayloadUnverified(StateShadowPath);
                    return (unverified ?? new LockState(), false);
                }

                if (!File.Exists(StatePath) && !File.Exists(StateShadowPath))
                {
                    try
                    {
                        var fresh = new LockState();
                        SaveState(fresh);
                        return (fresh, true);
                    }
                    catch
                    {
                        return (new LockState(), false);
                    }
                }

                try
                {
                    key = GetOrCreateHmacKey();
                }
                catch
                {
                    var unverified = TryReadStatePayloadUnverified(StatePath) ?? TryReadStatePayloadUnverified(StateShadowPath);
                    return (unverified ?? new LockState(), false);
                }
            }

            if (key is null)
                return (new LockState(), false);

            var main = TryReadSignedState(StatePath, key);
            if (main.Ok && main.State is not null)
                return (main.State, true);

            // Tamper or corruption fallback: recover from shadow copy
            var shadow = TryReadSignedState(StateShadowPath, key);
            if (shadow.Ok && shadow.State is not null)
            {
                SaveState(shadow.State);
                AppendAudit("warn", "State file tamper/corruption detected; restored from HMAC-verified shadow copy.");
                return (shadow.State, false);
            }

            if (!File.Exists(StatePath) && !File.Exists(StateShadowPath))
            {
                var fresh = new LockState();
                SaveState(fresh);
                return (fresh, true);
            }

            return (new LockState(), false);
        }
    }

    private static LockState? TryReadStatePayloadUnverified(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var raw = File.ReadAllText(path, Encoding.UTF8);
            var env = JsonSerializer.Deserialize<SignedEnvelope<LockState>>(raw, JsonOpts);
            return env?.Payload;
        }
        catch { }
        return null;
    }

    private static (bool Ok, LockState? State) TryReadSignedState(string path, byte[] key)
    {
        if (!File.Exists(path)) return (false, null);
        try
        {
            var raw = File.ReadAllText(path, Encoding.UTF8);
            var env = JsonSerializer.Deserialize<SignedEnvelope<LockState>>(raw, JsonOpts);
            if (CryptoHelper.TryVerifyEnvelope(env, key, JsonOpts, out var state) && state is not null)
                return (true, state);
        }
        catch { }
        return (false, null);
    }

    public static void SaveState(LockState state)
    {
        lock (FileLock)
        {
            EnsureDirectories();
            var key = GetOrCreateHmacKey();
            var env = CryptoHelper.SignEnvelope(state, key, JsonOpts);
            var json = JsonSerializer.Serialize(env, JsonOpts);
            AtomicWriteText(StatePath, json);
            AtomicWriteText(StateShadowPath, json);
        }
    }

    public static FocusStats LoadStats()
    {
        lock (FileLock)
        {
            EnsureDirectories();
            if (!File.Exists(StatsPath))
                return NormalizeStats(new FocusStats());
            try
            {
                var s = JsonSerializer.Deserialize<FocusStats>(File.ReadAllText(StatsPath, Encoding.UTF8), JsonOpts) ?? new FocusStats();
                return NormalizeStats(s);
            }
            catch
            {
                return NormalizeStats(new FocusStats());
            }
        }
    }

    public static FocusStats NormalizeStats(FocusStats s)
    {
        var today = DateTime.Now.Date;
        var todayKey = today.ToString("yyyy-MM-dd");
        if (s.CurrentDateKey != todayKey)
        {
            if (s.FocusMinutesToday > 0 && s.LastActiveDateKey != todayKey)
            {
                var prevDate = DateTime.TryParse(s.LastActiveDateKey, out var ld) ? ld.Date : DateTime.MinValue;
                if (prevDate == today.AddDays(-1))
                    s.StreakDays = Math.Max(1, s.StreakDays);
            }
            s.CurrentDateKey = todayKey;
            s.FocusMinutesToday = 0;
            s.BlockedToday = 0;
        }

        // Ensure 7-day buckets exist
        var map = s.History.ToDictionary(x => x.DateKey, x => x.Minutes);
        map[todayKey] = Math.Max(map.GetValueOrDefault(todayKey, 0), s.FocusMinutesToday);
        var buckets = new List<DayFocusBucket>();
        for (int i = 6; i >= 0; i--)
        {
            var d = today.AddDays(-i);
            var key = d.ToString("yyyy-MM-dd");
            buckets.Add(new DayFocusBucket
            {
                DateKey = key,
                Day = d.ToString("ddd"),
                Minutes = map.GetValueOrDefault(key, 0)
            });
        }
        s.History = buckets;
        return s;
    }

    public static void SaveStats(FocusStats stats)
    {
        lock (FileLock)
        {
            EnsureDirectories();
            stats = NormalizeStats(stats);
            AtomicWriteText(StatsPath, JsonSerializer.Serialize(stats, JsonOpts));
        }
    }

    public static void IncrementBlocked(int delta = 1)
    {
        var stats = LoadStats();
        stats.BlockedToday += delta;
        SaveStats(stats);
    }

    public static void AddFocusMinutes(int minutes)
    {
        if (minutes <= 0) return;
        var stats = LoadStats();
        var todayKey = DateTime.Now.ToString("yyyy-MM-dd");
        if (stats.LastActiveDateKey != todayKey)
        {
            var prev = DateTime.TryParse(stats.LastActiveDateKey, out var ld) ? ld.Date : DateTime.MinValue;
            stats.StreakDays = prev == DateTime.Now.Date.AddDays(-1) ? stats.StreakDays + 1 : 1;
            stats.LastActiveDateKey = todayKey;
        }
        stats.FocusMinutesToday += minutes;
        SaveStats(stats);
    }

    public static void AppendAudit(string type, string message)
    {
        lock (FileLock)
        {
            try
            {
                EnsureDirectories();
                var entry = new AuditLogEntry
                {
                    TimestampUtc = DateTimeOffset.UtcNow,
                    Type = type,
                    Message = message
                };
                File.AppendAllText(AuditPath, JsonSerializer.Serialize(entry, CompactJsonOpts) + "\n", Encoding.UTF8);
                // Keep audit log bounded (~4 MB max, retaining latest 2000 entries)
                var fi = new FileInfo(AuditPath);
                if (fi.Exists && fi.Length > 4 * 1024 * 1024)
                {
                    var tail = File.ReadAllLines(AuditPath, Encoding.UTF8).TakeLast(2000).ToArray();
                    AtomicWriteText(AuditPath, string.Join("\n", tail) + "\n");
                }
            }
            catch { }
        }
    }

    public static List<AuditLogEntry> ReadRecentAudit(int maxEntries = 80)
    {
        lock (FileLock)
        {
            var result = new List<AuditLogEntry>();
            if (!File.Exists(AuditPath)) return result;
            try
            {
                var lines = File.ReadAllLines(AuditPath, Encoding.UTF8);
                foreach (var line in lines.Reverse().Take(maxEntries))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var e = JsonSerializer.Deserialize<AuditLogEntry>(line, JsonOpts);
                    if (e is not null) result.Add(e);
                }
            }
            catch { }
            return result;
        }
    }

    public static void AtomicWriteText(string path, string contents)
    {
        var dir = Path.GetDirectoryName(path) ?? BaseDir;
        Directory.CreateDirectory(dir);
        var tmp = Path.Combine(dir, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(tmp, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(tmp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp))
            {
                try { File.Delete(tmp); } catch { }
            }
        }
    }
}
