using System.Security.Cryptography;
using AegisLock.Core;
using Xunit;

namespace AegisLock.Core.Tests;

public sealed class CoreTests
{
    [Fact]
    public void Crypto_Pbkdf2_RoundTrip_And_RejectWrongPassword()
    {
        var (salt, hash) = CryptoHelper.HashSecret("StrongFocus!2026", 50_000);
        Assert.True(CryptoHelper.VerifySecret("StrongFocus!2026", salt, hash, 50_000));
        Assert.False(CryptoHelper.VerifySecret("WrongPassword", salt, hash, 50_000));
        Assert.False(CryptoHelper.VerifySecret("", salt, hash, 50_000));
    }

    [Fact]
    public void Crypto_HmacEnvelope_DetectsTampering()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var state = new LockState { Active = true, ActiveProfileName = "Study", TotalSeconds = 3600 };
        var env = CryptoHelper.SignEnvelope(state, key, ConfigStore.JsonOpts);

        Assert.True(CryptoHelper.TryVerifyEnvelope(env, key, ConfigStore.JsonOpts, out var verified));
        Assert.NotNull(verified);
        Assert.True(verified!.Active);

        // Tamper payload
        env.Payload.Active = false;
        Assert.False(CryptoHelper.TryVerifyEnvelope(env, key, ConfigStore.JsonOpts, out _));
    }

    [Fact]
    public void ServiceBundles_YouTubeBundle_IncludesStreamingAndApiDomains()
    {
        var profile = new FocusProfile
        {
            Id = "test",
            EnabledBundles = new() { "gemini", "google-core", "youtube" },
            CustomDomains = new() { "https://ayoub314.vercel.app/lessons" }
        };
        var expanded = ServiceBundles.ExpandDomains(profile);
        Assert.Contains("youtube.com", expanded);
        Assert.Contains("youtu.be", expanded);
        Assert.Contains("googlevideo.com", expanded);
        Assert.Contains("ytimg.com", expanded);
        Assert.Contains("ggpht.com", expanded);
        Assert.Contains("youtubei.googleapis.com", expanded);
        Assert.Contains("jnn-pa.googleapis.com", expanded);
        Assert.Contains("ayoub314.vercel.app", expanded);
        Assert.Contains("gemini.google.com", expanded);
    }

    [Fact]
    public void ProcessFilter_NormalizeDomain_StripsSchemePathPort()
    {
        Assert.Equal("youtube.com", ProcessFilter.NormalizeDomain("https://youtube.com/watch?v=123"));
        Assert.Equal("ayoub314.vercel.app", ProcessFilter.NormalizeDomain("HTTP://ayoub314.vercel.app:443/path"));
        Assert.Equal("", ProcessFilter.NormalizeDomain("not a domain"));
    }

    [Fact]
    public void ProcessFilter_BlocksEdgeBrowser_AllowsWebView2()
    {
        var cfg = ConfigStore.CreateDefaultConfig();
        Assert.False(ProcessFilter.IsAllowedExecutablePath(
            @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
            cfg,
            @"C:\Program Files\AegisLock"));

        Assert.True(ProcessFilter.IsAllowedExecutablePath(
            @"C:\Program Files (x86)\Microsoft\EdgeWebView\Application\131.0.2903.51\msedgewebview2.exe",
            cfg,
            @"C:\Program Files\AegisLock"));

        Assert.True(ProcessFilter.IsAllowedExecutablePath(
            @"C:\Program Files\AegisLock\guard\AegisLock.Guard.exe",
            cfg,
            @"C:\Program Files\AegisLock"));
    }

    [Fact]
    public void LimitsGenerator_ProducesValidIntegerAnswers()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            var ch = LimitsChallengeGenerator.GenerateLimit(seed);
            Assert.Equal("limits", ch.Mode);
            Assert.Contains("lim", ch.Prompt);
            Assert.True(int.TryParse(ch.Answer, out int val) && val > 0, $"Invalid limit answer: {ch.Answer} for {ch.Prompt}");
        }
    }

    [Fact]
    public void LimitsGenerator_MultiLimit_AllTiersReturnDistinctExactIntegers()
    {
        foreach (var diff in new[] { "standard", "hard", "brutal" })
        {
            for (int n = 1; n <= 5; n++)
            {
                var ch = LimitsChallengeGenerator.GenerateMultiLimit(n, diff, 42 + n);
                Assert.Equal("limits", ch.Mode);
                var lines = ch.Prompt.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                var answers = ch.Answer.Split(',', StringSplitOptions.RemoveEmptyEntries);
                Assert.Equal(n, lines.Length);
                Assert.Equal(n, answers.Length);
                Assert.Equal(n, lines.Distinct().Count());
                foreach (var a in answers)
                    Assert.True(int.TryParse(a, out int v) && v > 0, $"Invalid multi-limit answer '{a}' in {ch.Prompt}");
            }
        }
    }

    [Fact]
    public void Crypto_NormalizeAnswer_HandlesMultiValueSeparators()
    {
        Assert.Equal("4,12", CryptoHelper.NormalizeAnswer(" 4, 12 "));
        Assert.Equal("4,12", CryptoHelper.NormalizeAnswer("+4; +12"));
        Assert.Equal("7", CryptoHelper.NormalizeAnswer(" +7 "));
    }

    [Fact]
    public void Cooldown_ExponentialEscalation()
    {
        Assert.Equal(30, LimitsChallengeGenerator.ComputeCooldownSeconds(1, true));
        Assert.Equal(60, LimitsChallengeGenerator.ComputeCooldownSeconds(2, true));
        Assert.Equal(120, LimitsChallengeGenerator.ComputeCooldownSeconds(3, true));
        Assert.Equal(300, LimitsChallengeGenerator.ComputeCooldownSeconds(4, true));
        Assert.Equal(30, LimitsChallengeGenerator.ComputeCooldownSeconds(5, false));
    }

    [Fact]
    public void ScheduleEvaluator_HandlesSameDayAndOvernightWindows()
    {
        var schedules = new List<FocusSchedule>
        {
            new() { Id = "day", Start = "08:00", End = "12:00", Days = new() { 1 }, Enabled = true },
            new() { Id = "night", Start = "22:00", End = "06:00", Days = new() { 1 }, Enabled = true },
        };

        // Monday 09:30 -> matches day
        var monMorning = new DateTime(2026, 1, 5, 9, 30, 0);
        Assert.Equal("day", ScheduleEvaluator.GetActiveSchedule(schedules, monMorning)?.Id);

        // Tuesday 03:00 -> matches overnight window started Monday 22:00
        var tueNight = new DateTime(2026, 1, 6, 3, 0, 0);
        Assert.Equal("night", ScheduleEvaluator.GetActiveSchedule(schedules, tueNight)?.Id);

        // Monday 15:00 -> none
        var monAfternoon = new DateTime(2026, 1, 5, 15, 0, 0);
        Assert.Null(ScheduleEvaluator.GetActiveSchedule(schedules, monAfternoon));
    }

    [Fact]
    public void Ipc_CompactJson_HasNoNewlines_AndRoundTripsLineDelimited()
    {
        var req = new IpcRequest
        {
            Command = "update_config",
            JsonPayload = System.Text.Json.JsonSerializer.Serialize(new { note = "line1\nline2" }, ConfigStore.JsonOpts)
        };
        var wireReq = System.Text.Json.JsonSerializer.Serialize(req, ConfigStore.CompactJsonOpts);
        Assert.DoesNotContain("\n", wireReq);
        Assert.DoesNotContain("\r", wireReq);

        using var srReq = new StringReader(wireReq + "\n");
        var decodedReq = System.Text.Json.JsonSerializer.Deserialize<IpcRequest>(srReq.ReadLine()!, ConfigStore.CompactJsonOpts);
        Assert.NotNull(decodedReq);
        Assert.Equal("update_config", decodedReq!.Command);

        var resp = new IpcResponse
        {
            Ok = true,
            Message = "ok",
            JsonData = System.Text.Json.JsonSerializer.Serialize(new { active = false, hmacValid = true }, ConfigStore.JsonOpts)
        };
        var wireResp = System.Text.Json.JsonSerializer.Serialize(resp, ConfigStore.CompactJsonOpts);
        Assert.DoesNotContain("\n", wireResp);
        Assert.DoesNotContain("\r", wireResp);

        using var srResp = new StringReader(wireResp + "\n");
        var decodedResp = System.Text.Json.JsonSerializer.Deserialize<IpcResponse>(srResp.ReadLine()!, ConfigStore.CompactJsonOpts);
        Assert.NotNull(decodedResp);
        Assert.True(decodedResp!.Ok);
    }
}
