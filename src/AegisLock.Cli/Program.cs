using System.Security.Principal;
using System.Text.Json;
using AegisLock.Core;

if (args.Length == 0)
{
    Console.WriteLine("Usage: aegislock-cli <status|check-uninstall|lock [minutes] [profileId]|unlock [--emergency|--password <pwd>]|harden-acl>");
    return 0;
}

string cmd = args[0].ToLowerInvariant();
switch (cmd)
{
    case "check-uninstall":
    {
        var (st, _) = ConfigStore.LoadStateVerified();
        var cfg = ConfigStore.LoadConfig();
        if (st.Active && cfg.Hardening.PreventUninstallWhileLocked)
        {
            Console.Error.WriteLine("AegisLock cannot be uninstalled while a Focus Shield lock is active.");
            return 1;
        }
        return 0;
    }

    case "harden-acl":
        ConfigStore.HardenDataDirAcl();
        return 0;

    case "status":
    {
        var resp = IpcClient.Send("status");
        if (resp is { Ok: true })
        {
            Console.WriteLine(resp.JsonData);
            return 0;
        }
        var (st, hmac) = ConfigStore.LoadStateVerified();
        Console.WriteLine(JsonSerializer.Serialize(new { serviceOnline = false, active = st.Active, hmacValid = hmac }, ConfigStore.JsonOpts));
        return 0;
    }

    case "lock":
    {
        int mins = args.Length >= 2 && int.TryParse(args[1], out var m) ? m : 90;
        string? profileId = args.Length >= 3 ? args[2] : null;
        var resp = IpcClient.Send("lock", new { durationMinutes = mins, profileId }, 5000);
        Console.WriteLine(resp?.Message ?? "Service unreachable.");
        return resp is { Ok: true } ? 0 : 1;
    }

    case "unlock":
    {
        bool emergency = args.Contains("--emergency", StringComparer.OrdinalIgnoreCase);
        if (emergency)
        {
            using var id = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(id);
            if (!id.IsSystem && !principal.IsInRole(WindowsBuiltInRole.Administrator))
            {
                Console.Error.WriteLine("Emergency unlock requires SYSTEM or Administrator privileges.");
                return 2;
            }
            var r = IpcClient.Send("verify_unlock", new { emergency = true }, 4000);
            Console.WriteLine(r?.Message ?? "Service unreachable.");
            return r is { Ok: true } ? 0 : 1;
        }

        int pwdIdx = Array.FindIndex(args, a => a.Equals("--password", StringComparison.OrdinalIgnoreCase));
        string pwd = pwdIdx >= 0 && pwdIdx + 1 < args.Length ? args[pwdIdx + 1] : "";
        var resp = IpcClient.Send("verify_unlock", new { answer = pwd }, 4000);
        Console.WriteLine(resp?.Message ?? "Service unreachable.");
        return resp is { Ok: true } ? 0 : 1;
    }

    default:
        Console.Error.WriteLine($"Unknown command: {cmd}");
        return 1;
}
