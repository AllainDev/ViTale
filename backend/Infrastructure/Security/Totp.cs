using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Security;

public static class Totp
{
    public const int Digits = 6;
    public const int StepSeconds = 30;

    /// <summary>20 byte ngẫu nhiên, mã hoá base32 (32 ký tự) — dạng các app Authenticator nhận.</summary>
    public static string GenerateSecret() => Base32.Encode(RandomNumberGenerator.GetBytes(20));

    public static long StepAt(DateTimeOffset time) => time.ToUnixTimeSeconds() / StepSeconds;

    public static string Compute(byte[] key, long step, int digits = Digits)
    {
        Span<byte> msg = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(msg, step);
        var hash = HMACSHA1.HashData(key, msg);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        var mod = 1;
        for (var i = 0; i < digits; i++) mod *= 10;
        return (binary % mod).ToString().PadLeft(digits, '0');
    }

    /// <summary>Trả bước khớp (trong cửa sổ ±1) hoặc null. Bỏ qua bước ≤ lastUsedStep (chống dùng lại).</summary>
    public static long? Verify(byte[] key, string? code, DateTimeOffset now, long? lastUsedStep)
    {
        if (code is null) return null;
        code = code.Trim().Replace(" ", "");
        if (code.Length != Digits || !code.All(char.IsAsciiDigit)) return null;
        var current = StepAt(now);
        for (var step = current - 1; step <= current + 1; step++)
        {
            if (lastUsedStep.HasValue && step <= lastUsedStep.Value) continue;
            var expected = Encoding.ASCII.GetBytes(Compute(key, step));
            if (CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(code))) return step;
        }
        return null;
    }

    public static string BuildOtpAuthUri(string username, string secretBase32)
    {
        var label = Uri.EscapeDataString($"ViTale Admin:{username}");
        return $"otpauth://totp/{label}?secret={secretBase32}&issuer={Uri.EscapeDataString("ViTale Admin")}&algorithm=SHA1&digits={Digits}&period={StepSeconds}";
    }
}