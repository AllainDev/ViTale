using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Services.Payments;

/// <summary>
/// V4-16: xác minh webhook SePay (docs/v4/10-THANH-TOAN-PREMIUM.md mục 8.3 bước 2–3):
/// <c>X-SePay-Signature == "sha256=" + hex_lower(HMAC_SHA256(secret, "{timestamp}." + rawBody))</c>, lệch giờ ≤ 300 giây.
/// </summary>
public static class SepaySignature
{
    public const int MaxSkewSeconds = 300;

    public static bool IsValid(string? signatureHeader, string? timestampHeader, byte[] rawBody, string secret, DateTimeOffset now)
    {
        if (signatureHeader is null || !long.TryParse(timestampHeader, out var ts)) return false;
        if (Math.Abs(now.ToUnixTimeSeconds() - ts) > MaxSkewSeconds) return false;

        var prefix = Encoding.UTF8.GetBytes($"{timestampHeader}.");
        var message = new byte[prefix.Length + rawBody.Length];
        prefix.CopyTo(message, 0);
        rawBody.CopyTo(message, prefix.Length);
        var expected = "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), message)).ToLowerInvariant();

        var a = Encoding.UTF8.GetBytes(expected);
        var b = Encoding.UTF8.GetBytes(signatureHeader);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}
