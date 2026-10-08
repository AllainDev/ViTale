namespace Application.Interfaces.Services;

using Application.DTOs;

public interface IAuthenticationService
{
    Task<OAuthValidationResult> ValidateOAuthTokenAsync(string provider, string token, CancellationToken ct = default);

    string GenerateJwt(Guid travelerId, string? email, bool isRegistered);

    /// <summary>
    /// V-XXX fix-admin-baseline: sinh JWT cho nhân viên với role=Admin (hoặc role tuỳ
    /// theo <paramref name="role"/>). Cùng secret/issuer/audience với traveler JWT — chỉ
    /// khác role claim. RequireAdminJwtAttribute kiểm tra result.Role == "Admin".
    /// </summary>
    string GenerateAdminJwt(Guid adminId, string username, string role = "Admin");

    /// <summary>
    /// Xác thực access token cho MỌI request thông thường.
    /// Hạn sử dụng LUÔN được kiểm tra — token hết hạn trả về null.
    /// </summary>
    JwtValidationResult? ValidateJwt(string token);

    /// <summary>
    /// Xác thực chữ ký / issuer / audience NHƯNG BỎ QUA hạn sử dụng.
    /// CHỈ được dùng trong luồng POST /auth/refresh để đọc danh tính từ
    /// access token đã hết hạn. TUYỆT ĐỐI không dùng ở nơi khác.
    /// </summary>
    JwtValidationResult? ValidateExpiredJwt(string token);

    /// <summary>Sinh refresh token thô (base64url, 64 byte ngẫu nhiên). Chỉ gửi cho client, KHÔNG lưu DB.</summary>
    string GenerateRefreshToken();

    /// <summary>Băm SHA-256 refresh token thô. ĐÂY là giá trị được lưu vào DB.</summary>
    string HashRefreshToken(string rawToken);

    /// <summary>Băm mật khẩu bằng Argon2id (định dạng PHC).</summary>
    string HashPassword(string password);

    /// <summary>Xác minh mật khẩu — chấp nhận cả Argon2id lẫn hash BCrypt cũ.</summary>
    bool VerifyPassword(string password, string passwordHash);

    /// <summary>True nếu hash nên được băm lại (BCrypt cũ / tham số Argon2id yếu hơn hiện tại).</summary>
    bool PasswordNeedsRehash(string passwordHash);
}
