using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AegisLock.Core;

public static class CryptoHelper
{
    public const int DefaultIterations = 210_000;

    public static (string SaltHex, string HashHex) HashSecret(string secret, int iterations = DefaultIterations)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(secret),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            32);
        return (Convert.ToHexString(salt).ToLowerInvariant(), Convert.ToHexString(hash).ToLowerInvariant());
    }

    public static bool VerifySecret(string secret, string saltHex, string expectedHashHex, int iterations = DefaultIterations)
    {
        if (string.IsNullOrEmpty(secret) || string.IsNullOrWhiteSpace(saltHex) || string.IsNullOrWhiteSpace(expectedHashHex))
            return false;
        try
        {
            var salt = Convert.FromHexString(saltHex);
            var expected = Convert.FromHexString(expectedHashHex);
            var actual = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(secret),
                salt,
                Math.Max(10_000, iterations),
                HashAlgorithmName.SHA256,
                expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch
        {
            return false;
        }
    }

    public static string ComputeHmacHex(string data, byte[] key)
    {
        using var hmac = new HMACSHA256(key);
        var sig = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(sig).ToLowerInvariant();
    }

    public static bool VerifyHmacHex(string data, byte[] key, string expectedHex)
    {
        if (string.IsNullOrWhiteSpace(expectedHex) || key.Length == 0)
            return false;
        try
        {
            var expected = Convert.FromHexString(expectedHex);
            using var hmac = new HMACSHA256(key);
            var actual = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch
        {
            return false;
        }
    }

    public static SignedEnvelope<T> SignEnvelope<T>(T payload, byte[] key, JsonSerializerOptions opts)
    {
        var payloadJson = JsonSerializer.Serialize(payload, opts);
        return new SignedEnvelope<T>
        {
            Payload = payload,
            HmacSha256Hex = ComputeHmacHex(payloadJson, key),
            WrittenAtUtc = DateTimeOffset.UtcNow
        };
    }

    public static bool TryVerifyEnvelope<T>(SignedEnvelope<T>? env, byte[] key, JsonSerializerOptions opts, out T? payload)
    {
        payload = default;
        if (env is null || env.Payload is null)
            return false;
        var payloadJson = JsonSerializer.Serialize(env.Payload, opts);
        if (!VerifyHmacHex(payloadJson, key, env.HmacSha256Hex))
            return false;
        payload = env.Payload;
        return true;
    }

    public static string NormalizeAnswer(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        // Support multi-limit answers separated by comma, semicolon, or whitespace
        // e.g. "+3, +5" / "3;5" / "3 5" -> "3,5"
        var s = raw.Trim();
        if (s.Contains(',') || s.Contains(';'))
        {
            var parts = s.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(p => p.TrimStart('+').Replace(" ", ""));
            return string.Join(",", parts);
        }
        return s.TrimStart('+').Replace(" ", "");
    }
}
