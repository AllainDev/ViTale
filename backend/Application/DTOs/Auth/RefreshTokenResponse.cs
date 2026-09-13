namespace Application.DTOs;

// H-2: JWT is never returned in the response body — it lives in the HttpOnly cookie.
// Only expiry metadata is returned so the client can schedule a refresh before expiry.
public record RefreshTokenResponse(DateTime ExpiresAt);