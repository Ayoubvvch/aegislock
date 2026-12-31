namespace AegisLock.Core;

public static class ProcessFilter
{
    public static readonly HashSet<string> DefaultHardBlockNames = new(StringComparer.OrdinalIgnoreCase)
    {
        // Browsers (except Chrome via exact path when allowed)
        "msedge.exe",
        "zen.exe",
        "firefox.exe",
        "brave.exe",
        "opera.exe",
        "vivaldi.exe",
        "iexplore.exe",
        "tor.exe",
        "chromium.exe",
        "waterfox.exe",
        "arc.exe",
        // Admin / bypass / shells (Session 1 ONLY — never kills Session 0 SSH!)
        "taskmgr.exe",
        "regedit.exe",
        "mmc.exe",
        "control.exe",
        "systemsettings.exe",
        "cmd.exe",
        "powershell.exe",
        "pwsh.exe",
        "wt.exe",
        "windowsterminal.exe",
        "procexp.exe",
        "procexp64.exe",
        "processhacker.exe",
        "systeminformer.exe",
        "autoruns.exe",
        "autoruns64.exe",
        "resmon.exe",
        "perfmon.exe",
        "msconfig.exe",
        "runonce.exe",
        "wsl.exe",
        "bash.exe",
        // Distractions / messengers / games / editors
        "whatsapp.root.exe",
        "whatsapp.exe",
        "telegram.exe",
        "discord.exe",
        "discordcanary.exe",
        "slack.exe",
        "spotify.exe",
        "steam.exe",
        "steamwebhelper.exe",
        "steamunlocked launcher.exe",
        "robloxplayerbeta.exe",
        "robloxstudio.exe",
        "epicgameslauncher.exe",
        "code.exe",
        "cursor.exe",
        "vlc.exe",
        "mpv.exe",
        "obs64.exe",
        "notepad.exe",
        "wordpad.exe",
        "sumatrapdf.exe",
        "applicationframehost.exe",
    };

    public static readonly HashSet<string> SystemShellAllowedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        @"C:\Windows\explorer.exe",
        @"C:\Windows\System32\PickerHost.exe",
        @"C:\Windows\System32\ShellHost.exe",
        @"C:\Windows\System32\dwm.exe",
        @"C:\Windows\System32\ctfmon.exe",
        @"C:\Windows\System32\sihost.exe",
        @"C:\Windows\System32\conhost.exe",
        @"C:\Windows\System32\LockApp.exe",
    };

    public static readonly string[] SystemShellAllowedPrefixes =
    {
        @"C:\Windows\SystemApps\ShellExperienceHost_",
        @"C:\Windows\SystemApps\Microsoft.Windows.StartMenuExperienceHost_",
        @"C:\Windows\SystemApps\MicrosoftWindows.Client.CBS_",
        @"C:\Windows\SystemApps\Microsoft.Windows.Search_",
        // WebView2 runtime host (used ONLY by AegisLock.App UI — NOT msedge.exe browser!)
        @"C:\Program Files (x86)\Microsoft\EdgeWebView\Application\",
        @"C:\Program Files\Microsoft\EdgeWebView\Application\",
    };

    public static readonly HashSet<string> AllowedShellWindowClasses = new(StringComparer.Ordinal)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "NotifyIconOverflowWindow",
        "Windows.UI.Core.CoreWindow",
    };

    public static string NormalizeDomain(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var s = raw.Trim().ToLowerInvariant();
        if (s.StartsWith("https://")) s = s[8..];
        else if (s.StartsWith("http://")) s = s[7..];
        var slash = s.IndexOf('/');
        if (slash >= 0) s = s[..slash];
        var q = s.IndexOf('?');
        if (q >= 0) s = s[..q];
        var colon = s.IndexOf(':');
        if (colon >= 0) s = s[..colon];
        s = s.Trim('.');
        if (string.IsNullOrEmpty(s) || !s.Contains('.') || s.Contains(' '))
            return string.Empty;
        return s;
    }

    public static HashSet<string> BuildActiveHardBlockSet(AegisConfig cfg)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (cfg.Hardening.BlockOtherBrowsers)
        {
            foreach (var b in new[] { "msedge.exe", "zen.exe", "firefox.exe", "brave.exe", "opera.exe", "vivaldi.exe", "iexplore.exe", "tor.exe", "chromium.exe", "waterfox.exe", "arc.exe" })
                set.Add(b);
        }
        if (cfg.Hardening.BlockTaskMgr)
        {
            foreach (var p in new[] { "taskmgr.exe", "procexp.exe", "procexp64.exe", "processhacker.exe", "systeminformer.exe", "resmon.exe", "perfmon.exe" })
                set.Add(p);
        }
        if (cfg.Hardening.BlockRegedit)
        {
            set.Add("regedit.exe");
            set.Add("autoruns.exe");
            set.Add("autoruns64.exe");
        }
        if (cfg.Hardening.BlockTerminals)
        {
            foreach (var t in new[] { "cmd.exe", "powershell.exe", "pwsh.exe", "wt.exe", "windowsterminal.exe", "wsl.exe", "bash.exe" })
                set.Add(t);
        }
        if (cfg.Hardening.BlockSettings)
        {
            foreach (var s in new[] { "mmc.exe", "control.exe", "systemsettings.exe", "msconfig.exe", "runonce.exe" })
                set.Add(s);
        }
        // Always hard-block distractions unless user explicitly added exact exe path
        foreach (var d in DefaultHardBlockNames)
        {
            if (d is "msedge.exe" or "zen.exe" or "firefox.exe" or "brave.exe" or "opera.exe" or "vivaldi.exe" or "iexplore.exe" or "tor.exe" or "chromium.exe" or "waterfox.exe" or "arc.exe"
                or "taskmgr.exe" or "procexp.exe" or "procexp64.exe" or "processhacker.exe" or "systeminformer.exe" or "resmon.exe" or "perfmon.exe"
                or "regedit.exe" or "autoruns.exe" or "autoruns64.exe"
                or "cmd.exe" or "powershell.exe" or "pwsh.exe" or "wt.exe" or "windowsterminal.exe" or "wsl.exe" or "bash.exe"
                or "mmc.exe" or "control.exe" or "systemsettings.exe" or "msconfig.exe" or "runonce.exe")
                continue;
            set.Add(d);
        }
        foreach (var extra in cfg.ExtraBlockedNames)
        {
            var e = extra.Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(e))
                set.Add(e.EndsWith(".exe") ? e : e + ".exe");
        }
        return set;
    }

    public static bool IsHardBlockedProcessName(string processNameOrExe, AegisConfig cfg)
    {
        var baseName = Path.GetFileName(processNameOrExe).Trim().ToLowerInvariant();
        if (!baseName.EndsWith(".exe")) baseName += ".exe";

        // If user explicitly whitelisted Edge or Brave as a protected browser, don't kill it
        if (baseName == "msedge.exe" && cfg.Browsers.Edge && cfg.AllowedApps.Any(a => Path.GetFileName(a).Equals("msedge.exe", StringComparison.OrdinalIgnoreCase)))
            return false;
        if (baseName == "brave.exe" && cfg.Browsers.Brave && cfg.AllowedApps.Any(a => Path.GetFileName(a).Equals("brave.exe", StringComparison.OrdinalIgnoreCase)))
            return false;

        return BuildActiveHardBlockSet(cfg).Contains(baseName);
    }

    public static bool IsAllowedExecutablePath(string? fullPath, AegisConfig cfg, string installDir)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            return true; // Protected system process (dwm/csrss) -> never kill

        string norm;
        try { norm = Path.GetFullPath(fullPath); }
        catch { norm = fullPath; }

        var baseName = Path.GetFileName(norm).ToLowerInvariant();

        // Always allow AegisLock's own binaries inside its install directory
        if (!string.IsNullOrWhiteSpace(installDir))
        {
            var normInstall = installDir.TrimEnd('\\') + "\\";
            if (norm.StartsWith(normInstall, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // EdgeWebView2 is strictly separated from msedge.exe browser
        if (baseName == "msedgewebview2.exe")
        {
            return norm.StartsWith(@"C:\Program Files (x86)\Microsoft\EdgeWebView\Application\", StringComparison.OrdinalIgnoreCase)
                || norm.StartsWith(@"C:\Program Files\Microsoft\EdgeWebView\Application\", StringComparison.OrdinalIgnoreCase);
        }

        if (IsHardBlockedProcessName(baseName, cfg))
            return false;

        if (SystemShellAllowedPaths.Contains(norm))
            return true;

        foreach (var allowed in cfg.AllowedApps)
        {
            if (string.Equals(norm, allowed, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        foreach (var prefix in SystemShellAllowedPrefixes)
        {
            if (norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        foreach (var prefix in cfg.AllowedPrefixes)
        {
            if (!string.IsNullOrWhiteSpace(prefix) && norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
