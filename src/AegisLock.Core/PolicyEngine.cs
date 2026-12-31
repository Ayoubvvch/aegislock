using System.Text.Json;
using Microsoft.Win32;

namespace AegisLock.Core;

public static class PolicyEngine
{
    private const string SysPolicySubKey = @"Software\Microsoft\Windows\CurrentVersion\Policies\System";

    private static readonly (string Id, string SubKey)[] BrowserKeys =
    {
        ("chrome", @"SOFTWARE\Policies\Google\Chrome"),
        ("edge", @"SOFTWARE\Policies\Microsoft\Edge"),
        ("brave", @"SOFTWARE\Policies\BraveSoftware\Brave"),
    };

    private static readonly Dictionary<string, int> BrowserLockdownDwords = new()
    {
        ["IncognitoModeAvailability"] = 1,   // Disabled
        ["DeveloperToolsAvailability"] = 2,  // Disabled
        ["BrowserGuestModeEnabled"] = 0,     // Disabled
        ["BrowserAddPersonEnabled"] = 0,     // Disabled
    };

    public static void BackupExistingPolicies()
    {
        if (File.Exists(ConfigStore.BackupPath))
            return;

        var backup = new PolicyBackup();
        foreach (var (id, subKey) in BrowserKeys)
        {
            var dwords = new Dictionary<string, RegistryValueSnapshot>();
            foreach (var name in BrowserLockdownDwords.Keys)
                dwords[name] = ReadSnapshot(Registry.LocalMachine, subKey, name);
            backup.BrowserDwords[id] = dwords;
            backup.BrowserBlocklists[id] = ReadStringTree(Registry.LocalMachine, subKey + @"\URLBlocklist");
            backup.BrowserAllowlists[id] = ReadStringTree(Registry.LocalMachine, subKey + @"\URLAllowlist");
        }

        foreach (var sid in FindUserSids())
        {
            var sk = $@"{sid}\{SysPolicySubKey}";
            backup.UserSystemPolicies[sid] = new Dictionary<string, RegistryValueSnapshot>
            {
                ["DisableTaskMgr"] = ReadSnapshot(Registry.Users, sk, "DisableTaskMgr"),
                ["DisableRegistryTools"] = ReadSnapshot(Registry.Users, sk, "DisableRegistryTools"),
            };
        }

        ConfigStore.AtomicWriteText(ConfigStore.BackupPath, JsonSerializer.Serialize(backup, ConfigStore.JsonOpts));
    }

    public static void ApplyPolicies(AegisConfig cfg, FocusProfile profile)
    {
        BackupExistingPolicies();
        var domains = ServiceBundles.ExpandDomains(profile);

        foreach (var (id, subKey) in BrowserKeys)
        {
            bool enabled = id switch
            {
                "chrome" => cfg.Browsers.Chrome,
                "edge" => cfg.Browsers.Edge,
                "brave" => cfg.Browsers.Brave,
                _ => false
            };
            if (!enabled) continue;

            try
            {
                using (var key = Registry.LocalMachine.CreateSubKey(subKey, writable: true))
                {
                    if (cfg.Hardening.BlockIncognitoAndDevTools)
                    {
                        foreach (var kv in BrowserLockdownDwords)
                        {
                            // Edge uses InPrivateModeAvailability instead of IncognitoModeAvailability
                            var name = id == "edge" && kv.Key == "IncognitoModeAvailability"
                                ? "InPrivateModeAvailability"
                                : kv.Key;
                            key.SetValue(name, kv.Value, RegistryValueKind.DWord);
                        }
                    }
                }

                // URLBlocklist = ["*"]
                DeleteSubKeySafe(Registry.LocalMachine, subKey + @"\URLBlocklist");
                using (var blk = Registry.LocalMachine.CreateSubKey(subKey + @"\URLBlocklist", writable: true))
                    blk.SetValue("1", "*", RegistryValueKind.String);

                // URLAllowlist
                DeleteSubKeySafe(Registry.LocalMachine, subKey + @"\URLAllowlist");
                using (var alw = Registry.LocalMachine.CreateSubKey(subKey + @"\URLAllowlist", writable: true))
                {
                    for (int i = 0; i < domains.Count; i++)
                        alw.SetValue((i + 1).ToString(), domains[i], RegistryValueKind.String);
                }
            }
            catch (Exception ex)
            {
                ConfigStore.AppendAudit("error", $"Policy apply failed for {id}: {ex.Message}");
            }
        }

        // System anti-bypass policies for all interactive user SIDs
        foreach (var sid in FindUserSids())
        {
            try
            {
                using var sk = Registry.Users.CreateSubKey($@"{sid}\{SysPolicySubKey}", writable: true);
                if (cfg.Hardening.BlockTaskMgr)
                    sk.SetValue("DisableTaskMgr", 1, RegistryValueKind.DWord);
                if (cfg.Hardening.BlockRegedit)
                    sk.SetValue("DisableRegistryTools", 1, RegistryValueKind.DWord);
            }
            catch { }
        }
    }

    public static void RestorePolicies()
    {
        PolicyBackup backup = new();
        if (File.Exists(ConfigStore.BackupPath))
        {
            try
            {
                backup = JsonSerializer.Deserialize<PolicyBackup>(File.ReadAllText(ConfigStore.BackupPath), ConfigStore.JsonOpts) ?? new();
            }
            catch { }
        }

        foreach (var (id, subKey) in BrowserKeys)
        {
            try
            {
                backup.BrowserDwords.TryGetValue(id, out var origDwords);
                foreach (var name in BrowserLockdownDwords.Keys.Concat(new[] { "InPrivateModeAvailability" }))
                {
                    if (origDwords is not null && origDwords.TryGetValue(name, out var snap) && snap.Exists)
                        WriteSnapshot(Registry.LocalMachine, subKey, name, snap);
                    else
                        DeleteValueSafe(Registry.LocalMachine, subKey, name);
                }

                DeleteSubKeySafe(Registry.LocalMachine, subKey + @"\URLBlocklist");
                if (backup.BrowserBlocklists.TryGetValue(id, out var origBlk) && origBlk.Count > 0)
                {
                    using var k = Registry.LocalMachine.CreateSubKey(subKey + @"\URLBlocklist", true);
                    foreach (var kv in origBlk) k.SetValue(kv.Key, kv.Value, RegistryValueKind.String);
                }

                DeleteSubKeySafe(Registry.LocalMachine, subKey + @"\URLAllowlist");
                if (backup.BrowserAllowlists.TryGetValue(id, out var origAlw) && origAlw.Count > 0)
                {
                    using var k = Registry.LocalMachine.CreateSubKey(subKey + @"\URLAllowlist", true);
                    foreach (var kv in origAlw) k.SetValue(kv.Key, kv.Value, RegistryValueKind.String);
                }

                CleanEmptyKey(Registry.LocalMachine, subKey);
            }
            catch { }
        }

        var sids = new HashSet<string>(FindUserSids(), StringComparer.OrdinalIgnoreCase);
        foreach (var k in backup.UserSystemPolicies.Keys) sids.Add(k);

        foreach (var sid in sids)
        {
            var sk = $@"{sid}\{SysPolicySubKey}";
            backup.UserSystemPolicies.TryGetValue(sid, out var orig);
            foreach (var name in new[] { "DisableTaskMgr", "DisableRegistryTools" })
            {
                if (orig is not null && orig.TryGetValue(name, out var snap) && snap.Exists)
                    WriteSnapshot(Registry.Users, sk, name, snap);
                else
                    DeleteValueSafe(Registry.Users, sk, name);
            }
        }

        try
        {
            if (File.Exists(ConfigStore.BackupPath))
                File.Delete(ConfigStore.BackupPath);
        }
        catch { }
    }

    public static List<string> FindUserSids()
    {
        var sids = new List<string>();
        try
        {
            foreach (var name in Registry.Users.GetSubKeyNames())
            {
                if (name.StartsWith("S-1-5-21-", StringComparison.OrdinalIgnoreCase) && !name.EndsWith("_Classes", StringComparison.OrdinalIgnoreCase))
                    sids.Add(name);
            }
        }
        catch { }
        return sids;
    }

    private static RegistryValueSnapshot ReadSnapshot(RegistryKey hive, string subKey, string name)
    {
        try
        {
            using var k = hive.OpenSubKey(subKey, writable: false);
            if (k is null) return new RegistryValueSnapshot { Exists = false };
            var val = k.GetValue(name);
            if (val is null) return new RegistryValueSnapshot { Exists = false };
            var kind = k.GetValueKind(name);
            return kind == RegistryValueKind.DWord
                ? new RegistryValueSnapshot { Exists = true, Kind = "DWord", DwordValue = Convert.ToInt32(val) }
                : new RegistryValueSnapshot { Exists = true, Kind = "String", StringValue = val.ToString() };
        }
        catch
        {
            return new RegistryValueSnapshot { Exists = false };
        }
    }

    private static void WriteSnapshot(RegistryKey hive, string subKey, string name, RegistryValueSnapshot snap)
    {
        using var k = hive.CreateSubKey(subKey, writable: true);
        if (snap.Kind == "DWord" && snap.DwordValue.HasValue)
            k.SetValue(name, snap.DwordValue.Value, RegistryValueKind.DWord);
        else if (snap.StringValue is not null)
            k.SetValue(name, snap.StringValue, RegistryValueKind.String);
    }

    private static Dictionary<string, string> ReadStringTree(RegistryKey hive, string subKey)
    {
        var dict = new Dictionary<string, string>();
        try
        {
            using var k = hive.OpenSubKey(subKey, writable: false);
            if (k is null) return dict;
            foreach (var vn in k.GetValueNames())
            {
                var v = k.GetValue(vn)?.ToString();
                if (v is not null) dict[vn] = v;
            }
        }
        catch { }
        return dict;
    }

    private static void DeleteSubKeySafe(RegistryKey hive, string subKey)
    {
        try { hive.DeleteSubKeyTree(subKey, throwOnMissingSubKey: false); } catch { }
    }

    private static void DeleteValueSafe(RegistryKey hive, string subKey, string name)
    {
        try
        {
            using var k = hive.OpenSubKey(subKey, writable: true);
            k?.DeleteValue(name, throwOnMissingValue: false);
        }
        catch { }
    }

    private static void CleanEmptyKey(RegistryKey hive, string subKey)
    {
        try
        {
            using var k = hive.OpenSubKey(subKey, writable: false);
            if (k is null) return;
            if (k.SubKeyCount == 0 && k.ValueCount == 0)
                hive.DeleteSubKey(subKey, throwOnMissingSubKey: false);
        }
        catch { }
    }
}
