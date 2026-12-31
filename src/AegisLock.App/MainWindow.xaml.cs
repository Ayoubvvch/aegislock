using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using AegisLock.Core;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace AegisLock.App;

public partial class MainWindow : Window
{
    private const string CurrentVersion = "1.0.3";
    private const string ReleasesApi = "https://api.github.com/repos/Ayoubvvch/aegislock/releases/latest";

    private sealed class UpdateInfo
    {
        public string Tag { get; set; } = "";
        public string Version { get; set; } = "";
        public string HtmlUrl { get; set; } = "";
        public string MsiUrl { get; set; } = "";
        public string MsiName { get; set; } = "";
        public string SumsUrl { get; set; } = "";
        public long SizeBytes { get; set; }
    }

    private UpdateInfo? _availableUpdate;
    private bool _autoUpdateChecked;
    private bool _updateInstalling;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int attrValue, int attrSize);

    private AegisConfig _cachedConfig = ConfigStore.LoadConfig();
    private GeneratedChallenge _sampleLimit = LimitsChallengeGenerator.GenerateMultiLimit(2, "hard");
    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd($"AegisLock/{CurrentVersion}");
        return c;
    }

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => EnableDarkTitleBar();
        Loaded += async (_, _) => await InitWebViewAsync();
    }

    private void EnableDarkTitleBar()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int dark = 1;
            // DWMWA_USE_IMMERSIVE_DARK_MODE (20 on Win10 20H1+ / Win11)
            DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        }
        catch { }
    }

    private async Task InitWebViewAsync()
    {
        try
        {
            var userData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AegisLock",
                "WebView2");
            Directory.CreateDirectory(userData);

            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await WebView.EnsureCoreWebView2Async(env);

            var uiDir = Path.Combine(AppContext.BaseDirectory, "ui");
            WebView.CoreWebView2.Settings.AreDevToolsEnabled = false;
            WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            WebView.CoreWebView2.Settings.IsStatusBarEnabled = false;

            WebView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "app.aegislock.local",
                uiDir,
                CoreWebView2HostResourceAccessKind.Allow);

            WebView.CoreWebView2.WebMessageReceived += OnWebMessage;
            WebView.CoreWebView2.Navigate("https://app.aegislock.local/index.html");
        }
        catch (WebView2RuntimeNotFoundException)
        {
            WebView.Visibility = Visibility.Collapsed;
            FallbackPanel.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            WebView.Visibility = Visibility.Collapsed;
            FallbackText.Text = $"Failed to initialize UI: {ex.Message}";
            FallbackPanel.Visibility = Visibility.Visible;
        }
    }

    private void DownloadWebView2_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("https://go.microsoft.com/fwlink/p/?LinkId=2124703") { UseShellExecute = true });
    }

    private void PostToJs(string type, object payload)
    {
        try
        {
            var json = JsonSerializer.Serialize(new { type, payload }, ConfigStore.JsonOpts);
            WebView.CoreWebView2?.PostWebMessageAsJson(json);
        }
        catch { }
    }

    private void SendToast(string message) => PostToJs("toast", new { message });

    private async Task PushStateAsync()
    {
        var resp = await IpcClient.SendAsync("get_state", null, 2000);
        if (resp is { Ok: true })
        {
            using var doc = JsonDocument.Parse(resp.JsonData);
            var root = JsonSerializer.Deserialize<Dictionary<string, object?>>(resp.JsonData, ConfigStore.JsonOpts) ?? new();
            root["sampleLimit"] = new { prompt = _sampleLimit.Prompt, answer = _sampleLimit.Answer };
            root["isPreview"] = false;
            root["updateInfo"] = BuildUpdateDto();
            PostToJs("state", root);

            // Keep local mirror for config updates
            _cachedConfig = ConfigStore.LoadConfig();
            return;
        }

        // Service not running fallback (direct read-only diagnostic mode)
        _cachedConfig = ConfigStore.LoadConfig();
        var (st, hmacOk) = ConfigStore.LoadStateVerified();
        var stats = ConfigStore.LoadStats();
        var prof = _cachedConfig.Profiles.FirstOrDefault(p => p.Id == _cachedConfig.ActiveProfileId) ?? _cachedConfig.Profiles[0];
        var fallback = new
        {
            version = CurrentVersion,
            language = _cachedConfig.Language,
            isPreview = false,
            serviceConnected = false,
            serviceStatus = "Service Offline",
            guardStatus = "Stopped",
            hmacValid = hmacOk,
            selectedDurationMinutes = _cachedConfig.SelectedDurationMinutes,
            activeProfileId = _cachedConfig.ActiveProfileId,
            hasPassword = _cachedConfig.HasPassword,
            unlockMode = _cachedConfig.UnlockMode,
            browsers = _cachedConfig.Browsers,
            hardening = _cachedConfig.Hardening,
            profiles = _cachedConfig.Profiles,
            bundles = ServiceBundles.All,
            allowedApps = _cachedConfig.AllowedApps,
            allowedPrefixes = _cachedConfig.AllowedPrefixes,
            hardBlockedNames = ProcessFilter.BuildActiveHardBlockSet(_cachedConfig).OrderBy(x => x).ToList(),
            schedules = _cachedConfig.Schedules,
            lockState = new
            {
                active = st.Active,
                remainingSeconds = 0,
                totalSeconds = st.TotalSeconds,
                blockedToday = stats.BlockedToday,
                profileName = prof.Name,
                unlockMode = _cachedConfig.UnlockMode
            },
            stats = new
            {
                focusMinutesToday = stats.FocusMinutesToday,
                streakDays = stats.StreakDays,
                blockedToday = stats.BlockedToday,
                last7Days = stats.History.Select(h => new { day = h.Day, minutes = h.Minutes }).ToList()
            },
            logs = ConfigStore.ReadRecentAudit(40).Select(l => new
            {
                ts = l.TimestampUtc.ToLocalTime().ToString("HH:mm:ss"),
                type = l.Type,
                msg = l.Message
            }).ToList(),
            sampleLimit = new { prompt = _sampleLimit.Prompt, answer = _sampleLimit.Answer },
            updateInfo = BuildUpdateDto()
        };
        PostToJs("state", fallback);
    }

    private object? BuildUpdateDto() => _availableUpdate is null
        ? null
        : new
        {
            tag = _availableUpdate.Tag,
            version = _availableUpdate.Version,
            htmlUrl = _availableUpdate.HtmlUrl,
            hasMsi = !string.IsNullOrEmpty(_availableUpdate.MsiUrl),
            sizeBytes = _availableUpdate.SizeBytes,
            installing = _updateInstalling
        };

    private async Task<bool> SaveConfigAsync(AegisConfig cfg)
    {
        var resp = await IpcClient.SendAsync("update_config", cfg, 2500);
        if (resp is not null)
        {
            if (!resp.Ok) SendToast(resp.Message);
            return resp.Ok;
        }
        try
        {
            ConfigStore.SaveConfig(cfg);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            SendToast("Service offline — start AegisLockService to save changes (data folder is SYSTEM-protected).");
            return false;
        }
        catch (Exception ex)
        {
            SendToast($"Save failed: {ex.Message}");
            return false;
        }
    }

    private async void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            string type = doc.RootElement.TryGetProperty("type", out var tEl) ? (tEl.GetString() ?? "") : "";
            var payload = doc.RootElement.TryGetProperty("payload", out var pEl) ? pEl : default;

            var prof = _cachedConfig.Profiles.FirstOrDefault(p => p.Id == _cachedConfig.ActiveProfileId) ?? _cachedConfig.Profiles[0];

            switch (type)
            {
                case "getState":
                    await PushStateAsync();
                    if (!_autoUpdateChecked)
                    {
                        _autoUpdateChecked = true;
                        _ = CheckUpdatesAsync(silent: true);
                    }
                    break;

                case "setLanguage":
                    _cachedConfig.Language = payload.GetProperty("lang").GetString() ?? "en";
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;

                case "setDuration":
                    _cachedConfig.SelectedDurationMinutes = payload.GetProperty("minutes").GetInt32();
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;

                case "toggleBundle":
                {
                    string bid = payload.GetProperty("bundleId").GetString() ?? "";
                    bool enabled = payload.TryGetProperty("enabled", out var en)
                        ? en.GetBoolean()
                        : !prof.EnabledBundles.Contains(bid);
                    if (enabled && !prof.EnabledBundles.Contains(bid)) prof.EnabledBundles.Add(bid);
                    if (!enabled) prof.EnabledBundles.Remove(bid);
                    if (await SaveConfigAsync(_cachedConfig))
                        SendToast($"Bundle updated ({ServiceBundles.ExpandDomains(prof).Count} domains)");
                    await PushStateAsync();
                    break;
                }

                case "addDomain":
                {
                    string raw = payload.GetProperty("domain").GetString() ?? "";
                    string dom = ProcessFilter.NormalizeDomain(raw);
                    if (string.IsNullOrEmpty(dom)) { SendToast("Invalid domain name."); break; }
                    if (!prof.CustomDomains.Contains(dom, StringComparer.OrdinalIgnoreCase))
                        prof.CustomDomains.Add(dom);
                    if (await SaveConfigAsync(_cachedConfig)) SendToast($"Added {dom}");
                    await PushStateAsync();
                    break;
                }

                case "removeDomain":
                {
                    string dom = payload.GetProperty("domain").GetString() ?? "";
                    prof.CustomDomains.RemoveAll(d => string.Equals(d, dom, StringComparison.OrdinalIgnoreCase));
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "toggleBrowser":
                {
                    string br = payload.GetProperty("browser").GetString() ?? "";
                    bool val = payload.GetProperty("value").GetBoolean();
                    if (br == "chrome") _cachedConfig.Browsers.Chrome = val;
                    else if (br == "edge") _cachedConfig.Browsers.Edge = val;
                    else if (br == "brave") _cachedConfig.Browsers.Brave = val;
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "browseApp":
                {
                    var dlg = new OpenFileDialog { Title = "Select Allowed Application", Filter = "Executables (*.exe)|*.exe" };
                    if (dlg.ShowDialog(this) == true)
                        PostToJs("pickedApp", new { path = dlg.FileName });
                    break;
                }

                case "addApp":
                {
                    string path = payload.GetProperty("path").GetString()?.Trim().Trim('"') ?? "";
                    if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { SendToast("Path must end with .exe"); break; }
                    if (!_cachedConfig.AllowedApps.Contains(path, StringComparer.OrdinalIgnoreCase))
                        _cachedConfig.AllowedApps.Add(path);
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "removeApp":
                {
                    string path = payload.GetProperty("path").GetString() ?? "";
                    _cachedConfig.AllowedApps.RemoveAll(a => string.Equals(a, path, StringComparison.OrdinalIgnoreCase));
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "toggleHardening":
                {
                    string key = payload.GetProperty("key").GetString() ?? "";
                    bool val = payload.GetProperty("value").GetBoolean();
                    var h = _cachedConfig.Hardening;
                    switch (key)
                    {
                        case "blockTaskMgr": h.BlockTaskMgr = val; break;
                        case "blockRegedit": h.BlockRegedit = val; break;
                        case "blockTerminals": h.BlockTerminals = val; break;
                        case "blockSettings": h.BlockSettings = val; break;
                        case "blockOtherBrowsers": h.BlockOtherBrowsers = val; break;
                        case "blockIncognitoAndDevTools": h.BlockIncognitoAndDevTools = val; break;
                        case "clockTamperProtection": h.ClockTamperProtection = val; break;
                        case "persistAcrossReboot": h.PersistAcrossReboot = val; break;
                        case "preventUninstallWhileLocked": h.PreventUninstallWhileLocked = val; break;
                        case "exponentialCooldown": h.ExponentialCooldown = val; break;
                    }
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "setUnlockMode":
                    _cachedConfig.UnlockMode = payload.GetProperty("mode").GetString() ?? "limits";
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;

                case "setPassword":
                {
                    string pwd = payload.GetProperty("password").GetString() ?? "";
                    var resp = await IpcClient.SendAsync("set_password", new { password = pwd }, 3000);
                    SendToast(resp?.Message ?? "Service offline — start AegisLockService first.");
                    await PushStateAsync();
                    break;
                }

                case "newSampleLimit":
                    _sampleLimit = LimitsChallengeGenerator.GenerateMultiLimit(
                        _cachedConfig.Hardening.LimitsRequiredCount,
                        _cachedConfig.Hardening.LimitsDifficulty);
                    await PushStateAsync();
                    break;

                case "setLimitsCount":
                    _cachedConfig.Hardening.LimitsRequiredCount = Math.Clamp(payload.GetProperty("count").GetInt32(), 1, 5);
                    _sampleLimit = LimitsChallengeGenerator.GenerateMultiLimit(
                        _cachedConfig.Hardening.LimitsRequiredCount,
                        _cachedConfig.Hardening.LimitsDifficulty);
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;

                case "setLimitsDifficulty":
                    _cachedConfig.Hardening.LimitsDifficulty = (payload.GetProperty("difficulty").GetString() ?? "hard").ToLowerInvariant() switch
                    {
                        "standard" => "standard",
                        "brutal" => "brutal",
                        _ => "hard"
                    };
                    _sampleLimit = LimitsChallengeGenerator.GenerateMultiLimit(
                        _cachedConfig.Hardening.LimitsRequiredCount,
                        _cachedConfig.Hardening.LimitsDifficulty);
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;

                case "selectProfile":
                    _cachedConfig.ActiveProfileId = payload.GetProperty("profileId").GetString() ?? _cachedConfig.ActiveProfileId;
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;

                case "addProfile":
                {
                    string name = payload.GetProperty("name").GetString()?.Trim() ?? "";
                    bool copy = payload.TryGetProperty("copy", out var cp) && cp.GetBoolean();
                    if (string.IsNullOrEmpty(name)) break;
                    var np = new FocusProfile
                    {
                        Id = "p-" + Guid.NewGuid().ToString("N")[..8],
                        Name = name,
                        Description = copy ? $"Duplicated from {prof.Name}" : "Custom focus profile.",
                        DefaultDurationMinutes = prof.DefaultDurationMinutes,
                        EnabledBundles = copy ? new(prof.EnabledBundles) : new() { "google-core" },
                        CustomDomains = copy ? new(prof.CustomDomains) : new()
                    };
                    _cachedConfig.Profiles.Add(np);
                    _cachedConfig.ActiveProfileId = np.Id;
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "deleteProfile":
                {
                    string pid = payload.GetProperty("profileId").GetString() ?? "";
                    if (_cachedConfig.Profiles.Count <= 1) { SendToast("Cannot delete the last profile."); break; }
                    _cachedConfig.Profiles.RemoveAll(p => p.Id == pid);
                    if (_cachedConfig.ActiveProfileId == pid)
                        _cachedConfig.ActiveProfileId = _cachedConfig.Profiles[0].Id;
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "addSchedule":
                {
                    _cachedConfig.Schedules.Add(new FocusSchedule
                    {
                        Id = "s-" + Guid.NewGuid().ToString("N")[..6],
                        Name = payload.GetProperty("name").GetString() ?? "Focus Block",
                        Start = payload.GetProperty("start").GetString() ?? "08:00",
                        End = payload.GetProperty("end").GetString() ?? "12:00",
                        ProfileId = payload.GetProperty("profileId").GetString() ?? _cachedConfig.ActiveProfileId,
                        Days = new() { 1, 2, 3, 4, 5, 6 },
                        Enabled = true
                    });
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "toggleSchedule":
                {
                    string id = payload.GetProperty("id").GetString() ?? "";
                    bool enabled = payload.GetProperty("enabled").GetBoolean();
                    var s = _cachedConfig.Schedules.FirstOrDefault(x => x.Id == id);
                    if (s is not null) s.Enabled = enabled;
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "deleteSchedule":
                {
                    string id = payload.GetProperty("id").GetString() ?? "";
                    _cachedConfig.Schedules.RemoveAll(x => x.Id == id);
                    await SaveConfigAsync(_cachedConfig);
                    await PushStateAsync();
                    break;
                }

                case "lock":
                {
                    int mins = payload.TryGetProperty("durationMinutes", out var dm) ? dm.GetInt32() : _cachedConfig.SelectedDurationMinutes;
                    var resp = await IpcClient.SendAsync("lock", new { durationMinutes = mins, profileId = _cachedConfig.ActiveProfileId }, 6000);
                    SendToast(resp?.Message ?? "AegisLockService is not running. Start the service or reinstall the MSI.");
                    await PushStateAsync();
                    break;
                }

                case "prepareUnlock":
                {
                    var resp = await IpcClient.SendAsync("prepare_unlock", null, 3000);
                    if (resp is { Ok: true })
                    {
                        var ch = JsonSerializer.Deserialize<ChallengePayload>(resp.JsonData, ConfigStore.JsonOpts);
                        if (ch is not null) PostToJs("unlockChallenge", ch);
                    }
                    else SendToast(resp?.Message ?? "Service unreachable.");
                    break;
                }

                case "verifyUnlock":
                {
                    string ans = payload.GetProperty("answer").GetString() ?? "";
                    var resp = await IpcClient.SendAsync("verify_unlock", new { answer = ans }, 3500);
                    PostToJs("unlockResult", new { ok = resp?.Ok ?? false, message = resp?.Message ?? "Service unreachable." });
                    await PushStateAsync();
                    break;
                }

                case "checkUpdates":
                    await CheckUpdatesAsync(silent: false);
                    break;

                case "installUpdate":
                    await InstallUpdateAsync();
                    break;

                case "exportConfig":
                {
                    var dlg = new SaveFileDialog { FileName = "aegislock-config.json", Filter = "JSON (*.json)|*.json" };
                    if (dlg.ShowDialog(this) == true)
                    {
                        File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(_cachedConfig, ConfigStore.JsonOpts));
                        SendToast("Config exported.");
                    }
                    break;
                }

                case "importConfig":
                {
                    var dlg = new OpenFileDialog { Filter = "JSON (*.json)|*.json" };
                    if (dlg.ShowDialog(this) == true)
                    {
                        var imp = JsonSerializer.Deserialize<AegisConfig>(File.ReadAllText(dlg.FileName), ConfigStore.JsonOpts);
                        if (imp is not null && await SaveConfigAsync(imp))
                        {
                            SendToast("Config imported.");
                            await PushStateAsync();
                        }
                    }
                    break;
                }

                case "exportLogs":
                {
                    var dlg = new SaveFileDialog { FileName = "aegislock-audit.json", Filter = "JSON (*.json)|*.json" };
                    if (dlg.ShowDialog(this) == true)
                    {
                        File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(ConfigStore.ReadRecentAudit(500), ConfigStore.JsonOpts));
                        SendToast("Audit log exported.");
                    }
                    break;
                }

                case "openDataDir":
                    ConfigStore.EnsureDirectories();
                    Process.Start(new ProcessStartInfo("explorer.exe", ConfigStore.BaseDir) { UseShellExecute = true });
                    break;
            }
        }
        catch (Exception ex)
        {
            SendToast($"Error: {ex.Message}");
        }
    }

    private static bool IsNewerVersion(string remoteRaw, string currentRaw)
    {
        var remoteClean = remoteRaw.Trim().TrimStart('v', 'V').Split('-')[0];
        var currentClean = currentRaw.Trim().TrimStart('v', 'V').Split('-')[0];
        if (Version.TryParse(remoteClean, out var rv) && Version.TryParse(currentClean, out var cv))
            return rv > cv;
        return !string.IsNullOrEmpty(remoteClean) && !string.Equals(remoteClean, currentClean, StringComparison.OrdinalIgnoreCase);
    }

    private async Task CheckUpdatesAsync(bool silent)
    {
        try
        {
            var json = await Http.GetStringAsync(ReleasesApi);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.TryGetProperty("tag_name", out var tn) ? (tn.GetString() ?? "") : "";
            var htmlUrl = root.TryGetProperty("html_url", out var hu) ? (hu.GetString() ?? "") : "";
            var cleanTag = tag.TrimStart('v', 'V');

            if (IsNewerVersion(cleanTag, CurrentVersion))
            {
                string msiUrl = "", msiName = "", sumsUrl = "";
                long msiSize = 0;
                if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var name = asset.TryGetProperty("name", out var n) ? (n.GetString() ?? "") : "";
                        var dl = asset.TryGetProperty("browser_download_url", out var u) ? (u.GetString() ?? "") : "";
                        var sz = asset.TryGetProperty("size", out var s) ? s.GetInt64() : 0;
                        if (name.EndsWith(".msi", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(msiUrl))
                        {
                            msiUrl = dl;
                            msiName = name;
                            msiSize = sz;
                        }
                        else if (name.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                        {
                            sumsUrl = dl;
                        }
                    }
                }

                _availableUpdate = new UpdateInfo
                {
                    Tag = string.IsNullOrWhiteSpace(tag) ? $"v{cleanTag}" : tag,
                    Version = cleanTag,
                    HtmlUrl = htmlUrl,
                    MsiUrl = msiUrl,
                    MsiName = msiName,
                    SumsUrl = sumsUrl,
                    SizeBytes = msiSize
                };
                Dispatcher.Invoke(() => PostToJs("updateAvailable", BuildUpdateDto()!));
                if (!silent)
                    Dispatcher.Invoke(() => SendToast($"Update available: {_availableUpdate.Tag} — click Update to install."));
            }
            else
            {
                _availableUpdate = null;
                Dispatcher.Invoke(() => PostToJs("updateAvailable", new { }));
                if (!silent)
                    Dispatcher.Invoke(() => SendToast($"You are on the latest version (v{CurrentVersion})."));
            }
        }
        catch
        {
            if (!silent)
                Dispatcher.Invoke(() => SendToast("Could not reach GitHub Releases (offline or rate-limited)."));
        }
    }

    private async Task InstallUpdateAsync()
    {
        if (_updateInstalling) return;
        if (_availableUpdate is null)
        {
            await CheckUpdatesAsync(silent: false);
            if (_availableUpdate is null) return;
        }

        // Never launch installer while Focus Shield is active
        var statusResp = await IpcClient.SendAsync("status", null, 1500);
        if (statusResp is { Ok: true })
        {
            using var sdoc = JsonDocument.Parse(statusResp.JsonData);
            if (sdoc.RootElement.TryGetProperty("active", out var act) && act.GetBoolean())
            {
                SendToast("Cannot install updates while Focus Shield is active.");
                return;
            }
        }

        if (string.IsNullOrEmpty(_availableUpdate.MsiUrl))
        {
            if (!string.IsNullOrEmpty(_availableUpdate.HtmlUrl))
                Process.Start(new ProcessStartInfo(_availableUpdate.HtmlUrl) { UseShellExecute = true });
            return;
        }

        _updateInstalling = true;
        PostToJs("updateAvailable", BuildUpdateDto()!);
        SendToast($"Downloading {_availableUpdate.MsiName}...");

        string tempMsi = Path.Combine(Path.GetTempPath(), $"AegisLock-update-{_availableUpdate.Version}.msi");
        try
        {
            using var dlClient = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            dlClient.DefaultRequestHeaders.UserAgent.ParseAdd($"AegisLock/{CurrentVersion}");

            var msiBytes = await dlClient.GetByteArrayAsync(_availableUpdate.MsiUrl);
            if (!string.IsNullOrEmpty(_availableUpdate.SumsUrl))
            {
                var sumsText = await dlClient.GetStringAsync(_availableUpdate.SumsUrl);
                string? expectedHex = null;
                foreach (var line in sumsText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && parts[1].TrimStart('*').Equals(_availableUpdate.MsiName, StringComparison.OrdinalIgnoreCase))
                    {
                        expectedHex = parts[0].Trim().ToLowerInvariant();
                        break;
                    }
                }
                if (!string.IsNullOrEmpty(expectedHex))
                {
                    var actualHex = Convert.ToHexString(SHA256.HashData(msiBytes)).ToLowerInvariant();
                    if (!string.Equals(actualHex, expectedHex, StringComparison.OrdinalIgnoreCase))
                    {
                        SendToast("SHA-256 verification failed! Update aborted for safety.");
                        return;
                    }
                }
            }

            await File.WriteAllBytesAsync(tempMsi, msiBytes);
            SendToast($"Launching installer for {_availableUpdate.Tag}...");
            Process.Start(new ProcessStartInfo("msiexec.exe", $"/i \"{tempMsi}\"") { UseShellExecute = true });
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            SendToast($"Update download failed: {ex.Message}");
        }
        finally
        {
            _updateInstalling = false;
            PostToJs("updateAvailable", BuildUpdateDto() ?? new { });
        }
    }
}
