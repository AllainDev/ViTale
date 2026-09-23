namespace Application.Interfaces.Services;

using Application.DTOs;

public interface IAuthenticationService
{
    Task<OAuthValidationResult> ValidateOAuthTokenAsync(string provider, string token, CancellationToken ct = default);

    string GenerateJwt(Guid travelerId, string? email, bool isRegistered);
    string GenerateAdminJwt(Guid adminId, string username);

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

    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}
