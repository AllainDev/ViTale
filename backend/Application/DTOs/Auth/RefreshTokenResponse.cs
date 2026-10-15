namespace Application.DTOs;

/// <summary>V4-24 (L1): JWT chỉ nằm trong cookie HttpOnly — không trả trong body (XSS gọi /auth/refresh không đọc được).</summary>
public record RefreshTokenResponse(DateTime ExpiresAt);