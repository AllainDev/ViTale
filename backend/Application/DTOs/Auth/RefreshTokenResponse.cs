namespace Application.DTOs;

public record RefreshTokenResponse(DateTime ExpiresAt, string? Token = null);