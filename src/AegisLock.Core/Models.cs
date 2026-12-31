using System.Text.Json.Serialization;

namespace AegisLock.Core;

public sealed class AegisConfig
{
    public int SchemaVersion { get; set; } = 1;
    public string Language { get; set; } = "en";
    public string ActiveProfileId { get; set; } = "study-ai-yt";
    public int SelectedDurationMinutes { get; set; } = 90;
    public string UnlockMode { get; set; } = "limits"; // limits | password | typing | timer

    public string PasswordSaltHex { get; set; } = "";
    public string PasswordHashHex { get; set; } = "";
    public int Pbkdf2Iterations { get; set; } = 210_000;

    public BrowserTargets Browsers { get; set; } = new();
    public HardeningSettings Hardening { get; set; } = new();
    public List<FocusProfile> Profiles { get; set; } = new();
    public List<FocusSchedule> Schedules { get; set; } = new();
    public List<string> AllowedApps { get; set; } = new();
    public List<string> AllowedPrefixes { get; set; } = new();
    public List<string> ExtraBlockedNames { get; set; } = new();

    [JsonIgnore]
    public bool HasPassword => !string.IsNullOrWhiteSpace(PasswordHashHex) && !string.IsNullOrWhiteSpace(PasswordSaltHex);
}

public sealed class BrowserTargets
{
    public bool Chrome { get; set; } = true;
    public bool Edge { get; set; } = true;
    public bool Brave { get; set; } = true;
}

public sealed class HardeningSettings
{
    public bool BlockTaskMgr { get; set; } = true;
    public bool BlockRegedit { get; set; } = true;
    public bool BlockTerminals { get; set; } = true;
    public bool BlockSettings { get; set; } = true;
    public bool BlockOtherBrowsers { get; set; } = true;
    public bool BlockIncognitoAndDevTools { get; set; } = true;
    public bool ClockTamperProtection { get; set; } = true;
    public bool PersistAcrossReboot { get; set; } = true;
    public bool PreventUninstallWhileLocked { get; set; } = true;
    public bool ExponentialCooldown { get; set; } = true;
    public int LimitsRequiredCount { get; set; } = 2; // 1..5 consecutive distinct limits
    public string LimitsDifficulty { get; set; } = "hard"; // standard | hard | brutal
}

public sealed class FocusProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "New Profile";
    public string Description { get; set; } = "";
    public int DefaultDurationMinutes { get; set; } = 90;
    public List<string> EnabledBundles { get; set; } = new();
    public List<string> CustomDomains { get; set; } = new();
}

public sealed class ServiceBundle
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
    public List<string> Domains { get; set; } = new();
}

public sealed class FocusSchedule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Focus Block";
    public string Start { get; set; } = "08:00"; // HH:mm
    public string End { get; set; } = "11:30";   // HH:mm
    public List<int> Days { get; set; } = new() { 1, 2, 3, 4, 5, 6 }; // 0=Sun..6=Sat
    public string ProfileId { get; set; } = "study-ai-yt";
    public bool Enabled { get; set; } = true;
}

public sealed class LockState
{
    public bool Active { get; set; }
    public string ActiveProfileId { get; set; } = "";
    public string ActiveProfileName { get; set; } = "";
    public string UnlockMode { get; set; } = "limits";
    public DateTimeOffset? LockedAtUtc { get; set; }
    public DateTimeOffset? EndsAtUtc { get; set; }
    public int TotalSeconds { get; set; }
    public long LockedAtTick64 { get; set; }
    public long RemainingSecondsAtSnapshot { get; set; }
    public DateTimeOffset? LastHeartbeatUtc { get; set; }
    public string LockedBy { get; set; } = "";
    public string? ScheduleId { get; set; }
    public DateTimeOffset? UnlockedAtUtc { get; set; }
    public string UnlockedBy { get; set; } = "";
    public int FailedAttempts { get; set; }
    public DateTimeOffset? CooldownUntilUtc { get; set; }
    public long CooldownUntilTick64 { get; set; }
    public string ActiveChallengeId { get; set; } = "";
    public string ActiveChallengePrompt { get; set; } = "";
    public string ActiveChallengeAnswerHash { get; set; } = "";
    public string ActiveChallengeSalt { get; set; } = "";
    public int ActiveChallengeCount { get; set; } = 1;
}

public sealed class SignedEnvelope<T>
{
    public T Payload { get; set; } = default!;
    public string HmacSha256Hex { get; set; } = "";
    public DateTimeOffset WrittenAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class DayFocusBucket
{
    public string DateKey { get; set; } = ""; // yyyy-MM-dd
    public string Day { get; set; } = "";     // Mon, Tue...
    public int Minutes { get; set; }
}

public sealed class FocusStats
{
    public string CurrentDateKey { get; set; } = DateTime.Now.ToString("yyyy-MM-dd");
    public int FocusMinutesToday { get; set; }
    public int BlockedToday { get; set; }
    public int StreakDays { get; set; }
    public string LastActiveDateKey { get; set; } = "";
    public List<DayFocusBucket> History { get; set; } = new();
}

public sealed class AuditLogEntry
{
    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;
    public string Type { get; set; } = "info"; // lock | unlock | block | warn | error | config
    public string Message { get; set; } = "";
}

public sealed class ChallengePayload
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Mode { get; set; } = "limits"; // limits | password | typing | timer
    public string Prompt { get; set; } = "";
    public int CooldownSecondsRemaining { get; set; }
    public int FailedAttempts { get; set; }
    public int RequiredCount { get; set; } = 1;
    public long RemainingSeconds { get; set; }
}

public sealed class IpcRequest
{
    public string Command { get; set; } = "";
    public string JsonPayload { get; set; } = "{}";
}

public sealed class IpcResponse
{
    public bool Ok { get; set; }
    public string Message { get; set; } = "";
    public string JsonData { get; set; } = "{}";
}

public sealed class RegistryValueSnapshot
{
    public bool Exists { get; set; }
    public string Kind { get; set; } = "None";
    public string? StringValue { get; set; }
    public int? DwordValue { get; set; }
}

public sealed class PolicyBackup
{
    public Dictionary<string, Dictionary<string, RegistryValueSnapshot>> BrowserDwords { get; set; } = new();
    public Dictionary<string, Dictionary<string, string>> BrowserBlocklists { get; set; } = new();
    public Dictionary<string, Dictionary<string, string>> BrowserAllowlists { get; set; } = new();
    public Dictionary<string, Dictionary<string, RegistryValueSnapshot>> UserSystemPolicies { get; set; } = new();
}
