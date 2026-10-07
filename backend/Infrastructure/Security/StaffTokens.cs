using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Security;

public static class StaffTokens
{
    private const string Crockford = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public static string NewSessionToken() => Base64Url(RandomNumberGenerator.GetBytes(32));
    public static string NewChallengeId() => Base64Url(RandomNumberGenerator.GetBytes(24));

    public static string Sha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    /// <summary>Mã khôi phục dạng XXXXX-XXXXX (Crockford, không I L O U).</summary>
    public static string NewRecoveryCode()
    {
        Span<char> c = stackalloc char[10];
        for (var i = 0; i < 10; i++) c[i] = Crockford[RandomNumberGenerator.GetInt32(Crockford.Length)];
        return $"{new string(c[..5])}-{new string(c[5..])}";
    }

    public static string NormalizeRecoveryCode(string code) =>
        code.Trim().Replace("-", "").Replace(" ", "").ToUpperInvariant();

    /// <summary>Mật khẩu tạm 16 ký tự (chữ + số), dùng khi tạo/đặt lại tài khoản nhân viên (V15).</summary>
    public static string NewTemporaryPassword()
    {
        const string chars = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        Span<char> c = stackalloc char[16];
        for (var i = 0; i < 16; i++) c[i] = chars[RandomNumberGenerator.GetInt32(chars.Length)];
        return new string(c);
    }

    private static string Base64Url(byte[] b) =>
        Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}