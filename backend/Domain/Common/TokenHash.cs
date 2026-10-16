using System.Security.Cryptography;
using System.Text;

namespace Domain.Common;

/// <summary>
/// V4-26 (L6): token trong link email (xác minh, đặt lại mật khẩu) chỉ lưu dạng SHA-256 hex —
/// lộ bản sao DB không dùng được link. Token gốc chỉ nằm trong email gửi đi.
/// </summary>
public static class TokenHash
{
    /// <summary>Token gốc mới: 32 ký tự hex chữ thường (cùng độ dài token cũ ⇒ link cũ / kiểm độ dài không đổi).</summary>
    public static string NewRaw() => RandomNumberGenerator.GetHexString(32, lowercase: true);

    public static string Sha256Hex(string raw) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));

    /// <summary>Token gốc khớp giá trị băm đã lưu (so thời gian không đổi).</summary>
    public static bool Matches(string? raw, string? storedHash) =>
        raw is not null && storedHash is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Sha256Hex(raw)), Encoding.UTF8.GetBytes(storedHash));
}
