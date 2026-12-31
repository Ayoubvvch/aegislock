using System.Security.Cryptography;

namespace AegisLock.Core;

public sealed record GeneratedChallenge(string Mode, string Prompt, string Answer);

public static class LimitsChallengeGenerator
{
    private static readonly string[] TypingPhrases =
    {
        "Deep focus builds mastery while distraction trades my future for cheap dopamine.",
        "I choose disciplined execution over impulse right now and honor my goal.",
        "Hard problems forge sharp minds so I stay locked in until the work is done.",
        "Short discomfort creates lasting freedom while quitting steals tomorrow's peace.",
        "Every minute of uninterrupted study compounds into unstoppable exam dominance.",
    };

    /// <summary>
    /// Generates a real analytical calculus limit challenge with an exact verified integer answer.
    /// Zero hardcoded single answer — prevents memorization or bypassing.
    /// </summary>
    public static GeneratedChallenge GenerateLimit(int difficultySeed = -1)
    {
        var rng = difficultySeed >= 0 ? new Random(difficultySeed) : Random.Shared;
        int kind = rng.Next(0, 8);

        return kind switch
        {
            // lim (x->0) sin(a*x) / sin(b*x) = k (with a = k*b)
            0 => MakeSinRatio(rng),
            // lim (x->0) (1 - cos(a*x)) / x^2 = a^2 / 2 (a even -> exact integer)
            1 => MakeOneMinusCos(rng),
            // lim (x->0) (e^(a*x) - 1 - a*x) / x^2 = a^2 / 2 (a even -> exact integer)
            2 => MakeExpTaylor(rng),
            // lim (x->0) (ln(1 + a*x) - b*x) / x = a - b
            3 => MakeLnLinear(rng),
            // lim (x->+inf) (a*x^2 + b*x + c) / (d*x^2 + e) = a / d (integer)
            4 => MakePolyRatio(rng),
            // lim (x->a) (x^2 - a^2) / (x - a) = 2*a
            5 => MakeDiffSquares(rng),
            // lim (x->0) (sqrt(1 + 2*k*x) - 1) / x = k
            6 => MakeSqrtConj(rng),
            // Compound sum of two limits -> L1 + L2
            _ => MakeCompoundSum(rng),
        };
    }

    private static GeneratedChallenge MakeSinRatio(Random rng)
    {
        int b = rng.Next(2, 6);
        int k = rng.Next(2, 9);
        int a = b * k;
        return new("limits", $"lim (x→0) [ sin({a}x) / sin({b}x) ] = ?", k.ToString());
    }

    private static GeneratedChallenge MakeOneMinusCos(Random rng)
    {
        int half = rng.Next(2, 6);
        int a = half * 2;
        int ans = (a * a) / 2;
        return new("limits", $"lim (x→0) [ (1 - cos({a}x)) / x² ] = ?", ans.ToString());
    }

    private static GeneratedChallenge MakeExpTaylor(Random rng)
    {
        int half = rng.Next(1, 5);
        int a = half * 2;
        int ans = (a * a) / 2;
        return new("limits", $"lim (x→0) [ (e^({a}x) - 1 - {a}x) / x² ] = ?", ans.ToString());
    }

    private static GeneratedChallenge MakeLnLinear(Random rng)
    {
        int a = rng.Next(4, 15);
        int b = rng.Next(1, a);
        int ans = a - b;
        return new("limits", $"lim (x→0) [ (ln(1 + {a}x) - {b}x) / x ] = ?", ans.ToString());
    }

    private static GeneratedChallenge MakePolyRatio(Random rng)
    {
        int d = rng.Next(2, 6);
        int k = rng.Next(2, 9);
        int a = d * k;
        int b = rng.Next(2, 19);
        int e = rng.Next(1, 15);
        return new("limits", $"lim (x→+∞) [ ({a}x² + {b}x - 3) / ({d}x² + {e}) ] = ?", k.ToString());
    }

    private static GeneratedChallenge MakeDiffSquares(Random rng)
    {
        int a = rng.Next(3, 16);
        return new("limits", $"lim (x→{a}) [ (x² - {a * a}) / (x - {a}) ] = ?", (2 * a).ToString());
    }

    private static GeneratedChallenge MakeSqrtConj(Random rng)
    {
        int k = rng.Next(2, 13);
        return new("limits", $"lim (x→0) [ (√(1 + {2 * k}x) - 1) / x ] = ?", k.ToString());
    }

    private static GeneratedChallenge MakeCompoundSum(Random rng)
    {
        int a = rng.Next(2, 7);
        int half = rng.Next(1, 4);
        int b = half * 2;
        int ans = a + (b * b) / 2;
        return new("limits", $"lim (x→0) [ tan({a}x)/x + (e^({b}x) - 1 - {b}x)/x² ] = ?", ans.ToString());
    }

    public static GeneratedChallenge GenerateTypingChallenge()
    {
        var idx = RandomNumberGenerator.GetInt32(TypingPhrases.Length);
        var phrase = TypingPhrases[idx];
        return new("typing", phrase, phrase);
    }

    public static int ComputeCooldownSeconds(int failedAttempts, bool exponential)
    {
        if (!exponential) return 30;
        return failedAttempts switch
        {
            <= 1 => 30,
            2 => 60,
            3 => 120,
            _ => 300
        };
    }
}
