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
        int kind = rng.Next(0, 14);
        return GenerateLimitByKind(rng, kind);
    }

    /// <summary>
    /// Generates N distinct analytical limit challenges matched to the configured difficulty tier.
    /// Answers are returned as comma-separated exact integers (e.g. "4, 12").
    /// </summary>
    public static GeneratedChallenge GenerateMultiLimit(int count = 2, string difficulty = "hard", int difficultySeed = -1)
    {
        int n = Math.Clamp(count, 1, 5);
        var rng = difficultySeed >= 0 ? new Random(difficultySeed) : Random.Shared;
        var normDiff = (difficulty ?? "hard").Trim().ToLowerInvariant();

        int[] pool = normDiff switch
        {
            "standard" => new[] { 0, 1, 2, 3, 4, 5, 6, 7 },
            "brutal" => new[] { 7, 8, 9, 10, 11, 12, 13 },
            _ => new[] { 1, 2, 3, 6, 7, 8, 9, 10, 11, 12, 13 }, // "hard" (default)
        };

        var usedPrompts = new HashSet<string>(StringComparer.Ordinal);
        var usedKinds = new HashSet<int>();
        var prompts = new List<string>(n);
        var answers = new List<string>(n);

        for (int i = 0; i < n; i++)
        {
            GeneratedChallenge ch = null!;
            for (int attempt = 0; attempt < 25; attempt++)
            {
                int kind = pool[rng.Next(pool.Length)];
                if (pool.Length >= n && usedKinds.Contains(kind) && attempt < 15)
                    continue;
                var candidate = GenerateLimitByKind(rng, kind);
                if (usedPrompts.Add(candidate.Prompt))
                {
                    usedKinds.Add(kind);
                    ch = candidate;
                    break;
                }
            }
            ch ??= GenerateLimitByKind(rng, pool[i % pool.Length]);
            prompts.Add(n == 1 ? ch.Prompt : $"L{i + 1}: {ch.Prompt}");
            answers.Add(ch.Answer);
        }

        string prompt = string.Join("\n", prompts);
        string answer = string.Join(",", answers);
        return new("limits", prompt, answer);
    }

    private static GeneratedChallenge GenerateLimitByKind(Random rng, int kind)
    {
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
            // Compound sum: tan(a*x)/x + (e^(b*x) - 1 - b*x)/x^2 = a + b^2/2
            7 => MakeCompoundSum(rng),
            // 2BAC/SM: (e^(a*x) - cos(b*x) - a*x) / x^2 = (a^2 + b^2) / 2
            8 => MakeExpMinusCos(rng),
            // 2BAC/SM: (ln(1 + a*x) - sin(b*x)) / x = a - b
            9 => MakeLnMinusSin(rng),
            // 2BAC/SM: (sqrt(1 + 2*a*x) - sqrt(1 - 2*b*x)) / x = a + b
            10 => MakeDoubleSqrtConj(rng),
            // 2BAC/SM: (1 - cos(a*x)) / sin^2(b*x) = 2*m^2 (a = 2*m*b)
            11 => MakeOneMinusCosOverSin2(rng),
            // 2BAC/SM: (e^(a*x) - e^(b*x)) / sin(c*x) = k (a - b = k*c)
            12 => MakeExpDiffOverSin(rng),
            // 2BAC/SM: (x * tan(a*x)) / (1 - cos(b*x)) = 2*m (a = m*b^2)
            _ => MakeXTanOverOneMinusCos(rng),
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

    private static GeneratedChallenge MakeExpMinusCos(Random rng)
    {
        int a = rng.Next(1, 4) * 2;
        int b = rng.Next(1, 4) * 2;
        int ans = (a * a + b * b) / 2;
        return new("limits", $"lim (x→0) [ (e^({a}x) - cos({b}x) - {a}x) / x² ] = ?", ans.ToString());
    }

    private static GeneratedChallenge MakeLnMinusSin(Random rng)
    {
        int a = rng.Next(6, 17);
        int b = rng.Next(2, a - 1);
        int ans = a - b;
        return new("limits", $"lim (x→0) [ (ln(1 + {a}x) - sin({b}x)) / x ] = ?", ans.ToString());
    }

    private static GeneratedChallenge MakeDoubleSqrtConj(Random rng)
    {
        int a = rng.Next(2, 9);
        int b = rng.Next(2, 9);
        int ans = a + b;
        return new("limits", $"lim (x→0) [ (√(1 + {2 * a}x) - √(1 - {2 * b}x)) / x ] = ?", ans.ToString());
    }

    private static GeneratedChallenge MakeOneMinusCosOverSin2(Random rng)
    {
        int b = rng.Next(1, 5);
        int m = rng.Next(1, 5);
        int a = 2 * m * b;
        int ans = 2 * m * m;
        string denom = b == 1 ? "sin²(x)" : $"sin²({b}x)";
        return new("limits", $"lim (x→0) [ (1 - cos({a}x)) / {denom} ] = ?", ans.ToString());
    }

    private static GeneratedChallenge MakeExpDiffOverSin(Random rng)
    {
        int c = rng.Next(2, 5);
        int k = rng.Next(2, 7);
        int b = rng.Next(1, 5);
        int a = b + k * c;
        return new("limits", $"lim (x→0) [ (e^({a}x) - e^({b}x)) / sin({c}x) ] = ?", k.ToString());
    }

    private static GeneratedChallenge MakeXTanOverOneMinusCos(Random rng)
    {
        int b = rng.Next(2, 4);
        int m = rng.Next(1, 5);
        int a = m * b * b;
        int ans = 2 * m;
        return new("limits", $"lim (x→0) [ (x·tan({a}x)) / (1 - cos({b}x)) ] = ?", ans.ToString());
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
