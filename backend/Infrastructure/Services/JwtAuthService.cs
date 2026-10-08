using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Application.Interfaces.Services;

namespace Infrastructure.Services;

using Application.DTOs;

/// <summary>JWT generation and validation using HS256 with a configurable secret.</summary>
public class JwtAuthService : IAuthenticationService
{
    private const string TravelerIdClaim = Domain.Common.Constants.TidClaimType;
    private const string IsRegisteredClaim = "reg";
    private const string RoleClaim = "role";
    private const int TokenExpiryMinutes = Domain.Common.Constants.AccessTokenLifetimeMinutes;

    private readonly string _secret;
    private readonly ILogger<JwtAuthService> _logger;

    public JwtAuthService(ILogger<JwtAuthService> logger)
    {
        _secret = Environment.GetEnvironmentVariable("JWT_SECRET")
                  ?? throw new InvalidOperationException("JWT_SECRET is required");
        if (_secret.Length < 32)
            throw new InvalidOperationException("JWT_SECRET must be at least 32 characters");
        _logger = logger;
    }

    // F-034: Argon2id thay BCrypt (BCrypt bỏ qua mọi byte sau vị trí 72). Hash BCrypt cũ
    // vẫn xác minh được và được nâng cấp khi đăng nhập thành công — xem PasswordHasher.
    public string HashPassword(string password) => PasswordHasher.Hash(password);

    public bool VerifyPassword(string password, string passwordHash) =>
        PasswordHasher.Verify(password, passwordHash);

    public bool PasswordNeedsRehash(string passwordHash) => PasswordHasher.NeedsRehash(passwordHash);

    public string GenerateJwt(Guid travelerId, string? email, bool isRegistered)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(TravelerIdClaim, travelerId.ToString()),
            new(IsRegisteredClaim, isRegistered.ToString().ToLowerInvariant()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
        };

        if (!string.IsNullOrEmpty(email))
            claims.Add(new(JwtRegisteredClaimNames.Email, email));

        var token = new JwtSecurityToken(
            issuer: "vitale.vn",
            audience: "app.vitale.vn",
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(TokenExpiryMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// V-XXX fix-admin-baseline: JWT cho nhân viên. Cùng key/issuer/audience với
    /// GenerateJwt; khác ở role claim + tid = adminId (JwtValidationResult.Id vẫn map
    /// từ tid). ValidateInternal không phân biệt admin/traveler ở tầng JWT — phân biệt ở
    /// RequireAdminJwtAttribute (check Role).
    /// </summary>
    public string GenerateAdminJwt(Guid adminId, string username, string role = "Admin")
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(TravelerIdClaim, adminId.ToString()),
            new(RoleClaim, role),
            new(JwtRegisteredClaimNames.Name, username),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
        };

        var token = new JwtSecurityToken(
            issuer: "vitale.vn",
            audience: "app.vitale.vn",
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(TokenExpiryMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        // 64 byte entropy, mã hoá base64url để an toàn khi đặt vào cookie/URL
        var randomBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string HashRefreshToken(string rawToken)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes); // 64 ký tự hex, in hoa
    }

    /// <summary>
    /// Xác thực access token cho request thông thường — LUÔN kiểm tra hạn.
    /// </summary>
    public JwtValidationResult? ValidateJwt(string token)
        => ValidateInternal(token, validateLifetime: true);

    /// <summary>
    /// CHỈ dùng trong luồng POST /auth/refresh: đọc danh tính từ access token đã hết hạn.
    /// Chữ ký / issuer / audience vẫn được kiểm tra đầy đủ; chỉ bỏ qua thời hạn.
    /// Quyền cấp token mới KHÔNG dựa vào method này mà dựa vào refresh token hợp lệ trong DB.
    /// </summary>
    public JwtValidationResult? ValidateExpiredJwt(string token)
        => ValidateInternal(token, validateLifetime: false);

    private JwtValidationResult? ValidateInternal(string token, bool validateLifetime)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        try
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
            var handler = new JwtSecurityTokenHandler();

            var parameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidIssuer = "vitale.vn",
                ValidateAudience = true,
                ValidAudience = "app.vitale.vn",
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                ClockSkew = TimeSpan.FromMinutes(1),
                ValidateLifetime = validateLifetime,
            };

            var principal = handler.ValidateToken(token, parameters, out var validated);
            var jwt = (JwtSecurityToken)validated;

            var tidClaim = jwt.Claims.FirstOrDefault(c => c.Type == TravelerIdClaim)?.Value;
            if (!Guid.TryParse(tidClaim, out var travelerId))
            {
                _logger.LogDebug("JWT missing or malformed '{Claim}' claim", TravelerIdClaim);
                return null;
            }

            var emailOrUsername = jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Email)?.Value
                                  ?? jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Name)?.Value
                                  ?? principal.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
            var isRegistered = bool.TryParse(
                jwt.Claims.FirstOrDefault(c => c.Type == IsRegisteredClaim)?.Value, out var reg) && reg;
            var role = jwt.Claims.FirstOrDefault(c => c.Type == RoleClaim)?.Value ?? "Traveler";

            return new JwtValidationResult(travelerId, emailOrUsername, isRegistered, role, jwt.IssuedAt);
        }
        catch (SecurityTokenExpiredException)
        {
            // Trường hợp bình thường khi access token hết hạn — không log Error
            _logger.LogDebug("JWT expired");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "JWT validation failed");
            return null;
        }
    }

    public async Task<OAuthValidationResult> ValidateOAuthTokenAsync(string provider, string token, CancellationToken ct = default)
    {
        return provider.ToUpperInvariant() switch
        {
            "GOOGLE"   => await ValidateGoogleTokenAsync(token, ct),
            "FACEBOOK" => await ValidateFacebookTokenAsync(token, ct),
            _ => new OAuthValidationResult(false, null, null, $"Unknown OAuth provider: {provider}")
        };
    }

    // ── Google ─────────────────────────────────────────────────────────────────
    // Validates the ID Token (JWT) issued by Google Sign-In via tokeninfo endpoint.
    private static async Task<OAuthValidationResult> ValidateGoogleTokenAsync(string accessToken, CancellationToken ct)
    {
        using var http = new HttpClient();
        // Use access_token parameter (not id_token) because @react-oauth/google implicit flow
        // returns an access_token, not a JWT id_token
        var response = await http.GetAsync(
            $"https://oauth2.googleapis.com/tokeninfo?access_token={Uri.EscapeDataString(accessToken)}", ct);

        if (!response.IsSuccessStatusCode)
            return new OAuthValidationResult(false, null, null, "Invalid Google ID token");

        var payload = await response.Content.ReadFromJsonAsync<GoogleTokenPayload>(ct);
        if (payload is null)
            return new OAuthValidationResult(false, null, null, "Empty Google token response");

        var expectedAud = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID");
        if (!string.IsNullOrEmpty(expectedAud) && payload.aud != expectedAud)
        {
            return new OAuthValidationResult(false, null, null, "Invalid Google audience (aud claim mismatch)");
        }

        return new OAuthValidationResult(true, payload.sub, payload.email, null);
    }

    // ── Facebook ───────────────────────────────────────────────────────────────
    // Validates a Facebook user access token via Graph API /me endpoint.
    // The token must have the `email` permission granted by the user.
    private static async Task<OAuthValidationResult> ValidateFacebookTokenAsync(string accessToken, CancellationToken ct)
    {
        using var http = new HttpClient();
        var url = $"https://graph.facebook.com/me?fields=id,email&access_token={Uri.EscapeDataString(accessToken)}";
        var response = await http.GetAsync(url, ct);

        if (!response.IsSuccessStatusCode)
            return new OAuthValidationResult(false, null, null, "Invalid Facebook access token");

        var payload = await response.Content.ReadFromJsonAsync<FacebookTokenPayload>(ct);
        if (payload is null || string.IsNullOrEmpty(payload.id))
            return new OAuthValidationResult(false, null, null, "Empty Facebook token response");

        return new OAuthValidationResult(true, payload.id, payload.email, null);
    }

    private record GoogleTokenPayload(string sub, string? email, string? aud, long exp);
    private record FacebookTokenPayload(string id, string? email);
}

