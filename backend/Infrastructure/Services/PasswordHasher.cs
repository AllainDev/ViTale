using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace Infrastructure.Services;

/// <summary>
/// Băm mật khẩu bằng Argon2id (F-034) — lựa chọn số 1 của OWASP Password Storage
/// Cheat Sheet: tốn bộ nhớ (khó dò bằng GPU/ASIC) và KHÔNG cắt ở 72 byte như BCrypt.
/// Định dạng lưu: chuẩn PHC  $argon2id$v=19$m=19456,t=2,p=1$&lt;salt b64&gt;$&lt;hash b64&gt;
/// Hash BCrypt cũ ($2a$/$2b$/$2y$) vẫn xác minh được; caller băm lại khi NeedsRehash = true
/// sau một lần đăng nhập thành công ⇒ chuyển dần, không bắt ai đổi mật khẩu.
/// </summary>
public static class PasswordHasher
{
    // OWASP (2025) cấu hình tối thiểu cho Argon2id: m = 19 MiB, t = 2, p = 1.
    public const int MemoryKiB   = 19_456;
    public const int Iterations  = 2;
    public const int Parallelism = 1;
    private const int SaltBytes  = 16;
    private const int HashBytes  = 32;
    private const string Prefix  = "$argon2id$";

    public static string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = Derive(password, salt, MemoryKiB, Iterations, Parallelism, HashBytes);
        return $"{Prefix}v=19$m={MemoryKiB},t={Iterations},p={Parallelism}${B64(salt)}${B64(hash)}";
    }

    public static bool Verify(string password, string? stored)
    {
        if (password is null || string.IsNullOrEmpty(stored)) return false;

        if (stored.StartsWith(Prefix, StringComparison.Ordinal))
            return VerifyArgon2(password, stored);

        if (IsBcrypt(stored))
        {
            try { return BCrypt.Net.BCrypt.Verify(password, stored); }
            catch { return false; }
        }

        return false;
    }

    /// <summary>True nếu hash là BCrypt cũ hoặc Argon2id với tham số yếu hơn hiện tại.</summary>
    public static bool NeedsRehash(string? stored)
    {
        if (string.IsNullOrEmpty(stored) || !stored.StartsWith(Prefix, StringComparison.Ordinal))
            return true;
        return !TryParse(stored, out var m, out var t, out var p, out _, out _)
               || m < MemoryKiB || t < Iterations || p != Parallelism;
    }

    private static bool VerifyArgon2(string password, string stored)
    {
        if (!TryParse(stored, out var m, out var t, out var p, out var salt, out var expected))
            return false;
        // Chặn chuỗi hash bị sửa để đòi tài nguyên quá lớn (DoS khi xác minh).
        if (m > 1_048_576 || t > 20 || p > 16 || expected.Length is < 16 or > 64)
            return false;
        var actual = Derive(password, salt, m, t, p, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static bool TryParse(string stored, out int m, out int t, out int p, out byte[] salt, out byte[] hash)
    {
        m = t = p = 0; salt = hash = Array.Empty<byte>();
        // ["", "argon2id", "v=19", "m=..,t=..,p=..", salt, hash]
        var parts = stored.Split('$');
        if (parts.Length != 6 || parts[1] != "argon2id" || parts[2] != "v=19") return false;
        foreach (var kv in parts[3].Split(','))
        {
            var pair = kv.Split('=');
            if (pair.Length != 2 || !int.TryParse(pair[1], out var v) || v <= 0) return false;
            switch (pair[0]) { case "m": m = v; break; case "t": t = v; break; case "p": p = v; break; default: return false; }
        }
        if (m == 0 || t == 0 || p == 0) return false;
        try { salt = FromB64(parts[4]); hash = FromB64(parts[5]); }
        catch (FormatException) { return false; }
        return salt.Length >= 8 && hash.Length > 0;
    }

    private static byte[] Derive(string password, byte[] salt, int m, int t, int p, int length)
    {
        using var argon = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = m,
            Iterations = t,
            DegreeOfParallelism = p,
        };
        return argon.GetBytes(length);
    }

    private static bool IsBcrypt(string s) =>
        s.StartsWith("$2a$", StringComparison.Ordinal) ||
        s.StartsWith("$2b$", StringComparison.Ordinal) ||
        s.StartsWith("$2y$", StringComparison.Ordinal);

    // PHC dùng base64 KHÔNG có dấu '=' ở cuối.
    private static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=');
    private static byte[] FromB64(string s) =>
        Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
}
