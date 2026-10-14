using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Application.DTOs;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using WebApi.Middleware;

namespace WebApi.Controllers;

public class AuthController : BaseController
{
    private const string JwtCookieName     = "vitale_jwt";
    private const string RefreshCookieName = "vitale_refresh_token";

    /// <summary>
    /// Path của cookie refresh token. Phải bao phủ cả /auth/refresh lẫn /auth/logout
    /// để logout đọc và thu hồi được token. Giá trị này phải GIỐNG HỆT khi set và khi xoá,
    /// nếu không trình duyệt sẽ không xoá đúng cookie.
    /// </summary>
    private const string RefreshCookiePath = "/api/v1/auth";

    private readonly IPassportAccountRepository _accounts;
    private readonly ITravelerRepository _travelers;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly Application.Interfaces.Services.IAuthenticationService _auth;
    private readonly IEmailService _emailService;
    private readonly IEmailValidationService _emailValidation;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthController> _logger;
    private readonly ApplicationDbContext _db;

    private readonly Application.Interfaces.Services.IStorageService _storage;

    public AuthController(
        IPassportAccountRepository accounts,
        ITravelerRepository travelers,
        IRefreshTokenRepository refreshTokens,
        Application.Interfaces.Services.IAuthenticationService auth,
        IEmailService emailService,
        IEmailValidationService emailValidation,
        IConfiguration config,
        ILogger<AuthController> logger,
        ApplicationDbContext db,
        Application.Interfaces.Services.IStorageService storage)
    {
        _storage = storage;
        _accounts = accounts;
        _travelers = travelers;
        _refreshTokens = refreshTokens;
        _auth = auth;
        _emailService = emailService;
        _emailValidation = emailValidation;
        _config = config;
        _logger = logger;
        _db = db;
    }

    /// <summary>GET /api/v1/auth/login/{provider}</summary>
    [HttpGet("auth/login/{provider}")]
    public IActionResult Login(string provider)
    {
        var properties = new Microsoft.AspNetCore.Authentication.AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(Callback))
        };
        return Challenge(properties, provider);
    }

    /// <summary>GET /api/v1/auth/access-denied</summary>
    [HttpGet("auth/access-denied")]
    public IActionResult AccessDenied()
    {
        return Redirect($"{_config["FrontendUrl"] ?? "http://localhost:3000"}/auth/callback?error=access_denied");
    }

    /// <summary>GET /api/v1/auth/callback</summary>
    [HttpGet("auth/callback")]
    public async Task<IActionResult> Callback(CancellationToken ct)
    {
        var result = await HttpContext.AuthenticateAsync(
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);

        var frontendUrl = _config["FrontendUrl"] ?? "http://localhost:3000";

        if (!result.Succeeded)
            return Redirect($"{frontendUrl}/auth/callback?error=auth_failed");

        var claims = result.Principal.Identities.FirstOrDefault()?.Claims;
        if (claims == null)
            return Redirect($"{frontendUrl}/auth/callback?error=no_claims");

        var oAuthUserId = claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var email = claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Email)?.Value;
        var name = claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Name)?.Value 
                ?? claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.GivenName)?.Value
                ?? claims.FirstOrDefault(c => c.Type == "name")?.Value
                ?? claims.FirstOrDefault(c => c.Type == "urn:google:name")?.Value;
        
        // ASP.NET Core usually puts provider name in AuthenticationMethod or we can deduce it from the identity auth type
        var providerString = result.Principal.Identity?.AuthenticationType ?? "Google";
        if (!Enum.TryParse<OAuthProvider>(providerString, true, out var provider))
            provider = OAuthProvider.Google;

        if (string.IsNullOrEmpty(oAuthUserId))
            return Redirect($"{frontendUrl}/auth/callback?error=missing_id");

        var account = await _accounts.GetByProviderAsync(provider.ToString(), oAuthUserId, ct);
        var traveler = await GetCurrentTravelerAsync();

        if (account == null)
        {
            if (!string.IsNullOrEmpty(email))
            {
                var existingEmailAccount = await _accounts.GetByEmailAsync(email, ct);
                if (existingEmailAccount != null)
                {
                    bool needsUpdate = false;
                    if (existingEmailAccount.OAuthProvider == null)
                    {
                        // Link existing email/password account to this OAuth provider
                        existingEmailAccount.LinkOAuthProvider(provider, oAuthUserId);
                        needsUpdate = true;
                    }
                    // If it already has an OAuthProvider, we just allow the login since the email matches
                    // We can optionally update the name if it's empty
                    if (string.IsNullOrEmpty(existingEmailAccount.FullName) && !string.IsNullOrEmpty(name))
                    {
                        existingEmailAccount.UpdateFullName(name);
                        needsUpdate = true;
                    }

                    if (needsUpdate)
                    {
                        await _accounts.UpdateAsync(existingEmailAccount, ct);
                    }
                    
                    account = existingEmailAccount;
                }
            }

            if (account == null)
            {
                // Create new account
                account = PassportAccount.CreateWithOAuth(provider, oAuthUserId, email ?? "", name);
                await _accounts.CreateAsync(account, ct);
            }
            
            traveler.LinkAccount(account.Id);
            await _travelers.UpdateAsync(traveler, ct);
        }
        else if (traveler.IsAnonymous)
        {
            // Account exists and the current session is anonymous.
            // Find the persistent traveler already linked to this account and use it,
            // migrating any data (dolls, XP) the user accumulated anonymously.
            var existingTraveler = await _travelers.GetByLinkedAccountIdAsync(account.Id, ct);
            if (existingTraveler != null)
            {
                await MigrateAnonymousDataAsync(traveler.Id, existingTraveler.Id, ct);
                traveler = existingTraveler;
            }
            else
            {
                traveler.LinkAccount(account.Id);
                await _travelers.UpdateAsync(traveler, ct);
            }
        }

        var jwt = _auth.GenerateJwt(traveler.Id, email, true);
        await IssueSessionAsync(traveler.Id, jwt, ct);
        _logger.LogInformation("OAuth login successful for TravelerId={TravelerId} Provider={Provider}", traveler.Id, provider);

        // C-2: Never expose JWT in URL query string (browser history, server logs, Referer headers).
        // The HttpOnly cookie set above carries the token; frontend reads identity via /auth/profile.
        return Redirect($"{frontendUrl}/auth/callback?status=success");
    }

    /// <summary>
    /// POST /api/v1/auth/refresh
    /// Xoay vòng refresh token: token cũ bị thu hồi, token mới được cấp.
    /// Nếu một token ĐÃ thu hồi được gửi lên (token reuse) → coi như bị trộm,
    /// thu hồi TOÀN BỘ phiên của traveler đó.
    /// </summary>
    [HttpPost("auth/refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var rawRefresh = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrWhiteSpace(rawRefresh))
        {
            ClearAuthCookies();
            throw new UnauthorizedException("No refresh token provided");
        }

        var stored = await _refreshTokens.GetByHashAsync(_auth.HashRefreshToken(rawRefresh), ct);

        if (stored is null)
        {
            ClearAuthCookies();
            throw new UnauthorizedException("Invalid refresh token");
        }

        // ── Phát hiện token reuse ────────────────────────────────────────────
        if (stored.IsRevoked)
        {
            _logger.LogWarning(
                "Refresh token reuse detected for TravelerId={TravelerId}. Revoking all sessions.",
                stored.TravelerId);
            await _refreshTokens.RevokeAllForTravelerAsync(stored.TravelerId, ct);
            ClearAuthCookies();
            throw new UnauthorizedException("Session revoked for security reasons. Please log in again.");
        }

        if (stored.IsExpired)
        {
            ClearAuthCookies();
            throw new UnauthorizedException("Refresh token expired. Please log in again.");
        }

        var traveler = await _travelers.GetByIdAsync(stored.TravelerId, ct);
        if (traveler is null)
        {
            ClearAuthCookies();
            throw new UnauthorizedException("Account no longer exists");
        }

        string? email = null;
        if (traveler.LinkedAccountId is not null)
            email = (await _accounts.GetByIdAsync(traveler.LinkedAccountId.Value, ct))?.Email;

        // ── Xoay vòng: thu hồi token cũ + cấp token mới trong MỘT lần save ───
        var newJwt        = _auth.GenerateJwt(traveler.Id, email, traveler.IsRegistered);
        var newRawRefresh = _auth.GenerateRefreshToken();
        var newEntity     = Domain.Entities.RefreshToken.Issue(
            traveler.Id,
            _auth.HashRefreshToken(newRawRefresh),
            DateTime.UtcNow.AddDays(Domain.Common.Constants.RefreshTokenLifetimeDays),
            GetClientIp());

        stored.Revoke(newEntity.Id);
        await _refreshTokens.AddAsync(newEntity, ct);
        await _refreshTokens.SaveChangesAsync(ct);

        WriteAuthCookies(newJwt, newRawRefresh);

        return Ok(new RefreshTokenResponse(
            DateTime.UtcNow.AddMinutes(Domain.Common.Constants.AccessTokenLifetimeMinutes),
            newJwt));
    }

    /// <summary>POST /api/v1/auth/logout — thu hồi refresh token ở server rồi xoá cookie.</summary>
    [HttpPost("auth/logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var rawRefresh = Request.Cookies[RefreshCookieName];
        if (!string.IsNullOrWhiteSpace(rawRefresh))
        {
            var stored = await _refreshTokens.GetByHashAsync(_auth.HashRefreshToken(rawRefresh), ct);
            if (stored is not null && !stored.IsRevoked)
            {
                stored.Revoke();
                await _refreshTokens.SaveChangesAsync(ct);
                _logger.LogInformation("Refresh token revoked on logout for TravelerId={TravelerId}", stored.TravelerId);
            }
        }

        ClearAuthCookies();
        return Ok(new { success = true, message = "Logged out successfully" });
    }

    /// <summary>V3-15: POST /api/v1/auth/logout-all — thu hồi mọi phiên của tài khoản (mọi thiết bị) rồi xoá cookie.</summary>
    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPost("auth/logout-all")]
    public async Task<IActionResult> LogoutAll(CancellationToken ct)
    {
        var traveler = await GetCurrentTravelerAsync();
        if (traveler.LinkedAccountId is not { } accountId) return Unauthorized(new { error = "Account required" });
        var revoked = await HttpContext.RequestServices.GetRequiredService<Admin.AccountSessionRevoker>().RevokeAllAsync(accountId, ct);
        _logger.LogInformation("Logout-all: revoked {Count} sessions for account {AccountId}", revoked, accountId);
        ClearAuthCookies();
        return Ok(new { success = true, revoked });
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Email/Password Authentication
    // ══════════════════════════════════════════════════════════════════════════

    /// <summary>POST /api/v1/auth/register - Register with email and password</summary>
    [HttpPost("auth/register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        // 1. Validate email format
        if (!_emailValidation.IsValidEmailFormat(request.Email))
            throw new AppException("VALIDATION_ERROR", 400, "Invalid email format or disposable email not allowed");

        // 2. Check if email domain is valid (DNS MX check)
        var isValidDomain = await _emailValidation.IsValidEmailDomainAsync(request.Email, ct);
        if (!isValidDomain)
            throw new AppException("VALIDATION_ERROR", 400, "Email domain does not exist");

        // 3. Check if email already exists
        var existingAccount = await _accounts.GetByEmailAsync(request.Email, ct);
        if (existingAccount != null)
            throw new AppException("AUTH_EMAIL_TAKEN", 409, "Email already registered");

        // 4. Hash password
        var passwordHash = _auth.HashPassword(request.Password);

        // 5. Create account
        var account = PassportAccount.CreateWithEmailPassword(request.Email, passwordHash, request.FullName);
        await _accounts.CreateAsync(account, ct);

        // 6. Link to current traveler or create new traveler
        var traveler = await GetCurrentTravelerAsync();
        if (traveler.IsAnonymous)
        {
            traveler.LinkAccount(account.Id);
            await _travelers.UpdateAsync(traveler, ct);
        }

        // 7. Send verification email
        var emailSent = await _emailService.SendEmailVerificationAsync(
            request.Email,
            request.FullName,
            account.EmailVerificationToken!,
            NormalizeLanguage(request.Language),
            ct);

        if (!emailSent)
        {
            _logger.LogWarning("Failed to send verification email to {Email}", request.Email);
        }

        _logger.LogInformation("New account registered: {Email}", request.Email);

        return Ok(new RegisterResponse(
            true,
            "Registration successful! Please check your email to verify your account."));
    }

    /// <summary>POST /api/v1/auth/login - Login with email and password</summary>
    [HttpPost("auth/login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        // 1. Find account by email
        var account = await _accounts.GetByEmailAsync(request.Email, ct);
        if (account == null)
            throw new AppException("AUTH_INVALID_CREDENTIALS", 401, "Invalid email or password");

        // 3. Verify password BEFORE khoá (không lộ khoá cho người không biết mật khẩu).
        if (account.PasswordHash == null || !_auth.VerifyPassword(request.Password, account.PasswordHash))
            throw new AppException("AUTH_INVALID_CREDENTIALS", 401, "Invalid email or password");

        // 2. Check if account is locked
        if (account.IsLocked)
            throw new AppException("AUTH_ACCOUNT_LOCKED", 401, "Account is locked. Please contact support.");

        // 4. Check email verification
        if (!account.IsEmailVerified)
            throw new AppException("AUTH_EMAIL_NOT_VERIFIED", 401, "Please verify your email before logging in");

        // 4b. F-034: nâng cấp hash cũ (BCrypt) lên Argon2id ngay khi đã biết mật khẩu đúng.
        //     Được lưu cùng lần UpdateAsync ở bước 5.
        if (_auth.PasswordNeedsRehash(account.PasswordHash))
            account.ChangePassword(_auth.HashPassword(request.Password));

        // 5. Update last login
        account.UpdateLastLogin();
        await _accounts.UpdateAsync(account, ct);

        // 6. Link to current traveler or find existing traveler.
        // First check if a Traveler is ALREADY linked to this account to prevent data loss!
        var existingTraveler = await _travelers.GetByLinkedAccountIdAsync(account.Id, ct);

        Traveler traveler;
        if (existingTraveler != null)
        {
            // Persistent traveler found. Migrate any dolls/XP the user collected
            // on the current anonymous session (different traveler) before switching.
            // Guard: cross-site request (Vercel -> api) may have no vitale_session cookie
            // -> Items["CurrentTraveler"] is null -> GetCurrentTravelerAsync() would throw.
            // In that case, skip migration (nothing to migrate from a cookieless session).
            var currentTraveler = HttpContext.Items["CurrentTraveler"] as Traveler;
            if (currentTraveler != null && currentTraveler.IsAnonymous && currentTraveler.Id != existingTraveler.Id)
            {
                await MigrateAnonymousDataAsync(currentTraveler.Id, existingTraveler.Id, ct);
            }
            traveler = existingTraveler;
        }
        else
        {
            // Try to get current anonymous session; if none exists (cross-site, no cookie)
            // create a brand-new traveler to link with this account.
            var currentTraveler = HttpContext.Items["CurrentTraveler"] as Traveler;
            if (currentTraveler == null)
            {
                var anonymousId = Guid.NewGuid().ToString("N")[..12];
                currentTraveler = Domain.Entities.Traveler.CreateAnonymous(anonymousId);
                await _travelers.CreateAsync(currentTraveler, ct);
            }
            traveler = currentTraveler;
            if (traveler.IsAnonymous)
            {
                traveler.LinkAccount(account.Id);
                await _travelers.UpdateAsync(traveler, ct);
            }
        }

        var jwt = _auth.GenerateJwt(traveler.Id, account.Email, true);
        await IssueSessionAsync(traveler.Id, jwt, ct);

        // M-5: Never log PII email at Info level in production logs.
        _logger.LogInformation("User logged in: TravelerId={TravelerId}", traveler.Id);

        return Ok(new
        {
            token = jwt,
            jwt = jwt,
            user = new { id = traveler.Id, email = account.Email, fullName = account.FullName, hasPassword = account.PasswordHash != null },
            expiresAt = DateTime.UtcNow.AddMinutes(15),
            traveler = new TravelerDto(traveler.Id, account.Email, true)
        });
    }

    /// <summary>GET /api/v1/auth/verify-email?token={token} - Verify email address</summary>
    [HttpGet("auth/verify-email")]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(token) || token.Length != 32)
            throw new AppException("AUTH_TOKEN_INVALID", 400, "Invalid verification token");

        // 1. Find account by token
        var account = await _accounts.GetByEmailVerificationTokenAsync(token, ct);
        if (account == null)
            throw new AppException("AUTH_TOKEN_INVALID", 400, "Invalid or expired verification token");

        // 2. Verify email
        var success = account.VerifyEmail(token);
        if (!success)
            throw new AppException("AUTH_TOKEN_INVALID", 400, "Invalid or expired verification token");

        // 3. Save
        await _accounts.UpdateAsync(account, ct);

        // 4. Send welcome email
        await _emailService.SendWelcomeEmailAsync(account.Email, account.FullName ?? "Traveler", NormalizeLanguage(null), ct);

        _logger.LogInformation("Email verified: {Email}", account.Email);

        return Ok(new { message = "Email verified successfully" });
    }

    /// <summary>POST /api/v1/auth/forgot-password - Request password reset</summary>
    [HttpPost("auth/forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        // Always return success to prevent email enumeration
        var successMessage = "If your email is registered, you will receive a password reset link.";

        // 1. Find account by email
        var account = await _accounts.GetByEmailAsync(request.Email, ct);
        if (account == null)
        {
            _logger.LogWarning("Password reset requested for non-existent email: {Email}", request.Email);
            return Ok(new ForgotPasswordResponse(true, successMessage));
        }

        // 2. Check if account is locked
        if (account.IsLocked)
        {
            _logger.LogWarning("Password reset requested for locked account: {Email}", request.Email);
            return Ok(new ForgotPasswordResponse(true, successMessage));
        }

        // 3. Generate reset token
        account.GeneratePasswordResetToken();
        await _accounts.UpdateAsync(account, ct);

        // 4. Send reset email
        var emailSent = await _emailService.SendPasswordResetAsync(
            account.Email,
            account.FullName ?? "User",
            account.PasswordResetToken!,
            NormalizeLanguage(null),
            ct);

        if (!emailSent)
        {
            _logger.LogError("Failed to send password reset email to {Email}", account.Email);
        }

        _logger.LogInformation("Password reset requested: {Email}", account.Email);

        return Ok(new ForgotPasswordResponse(true, successMessage));
    }

    /// <summary>GET /api/v1/auth/reset-password - Validate reset token</summary>
    [HttpGet("auth/reset-password")]
    public async Task<IActionResult> ValidateResetToken([FromQuery] string token, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(token))
            throw new AppException("AUTH_TOKEN_INVALID", 400, "Token is required");

        var account = await _accounts.GetByPasswordResetTokenAsync(token, ct);
        if (account == null)
            throw new AppException("AUTH_TOKEN_INVALID", 400, "Invalid or expired reset token");

        if (account.PasswordResetTokenExpiresAt == null || DateTime.UtcNow > account.PasswordResetTokenExpiresAt)
            throw new AppException("AUTH_TOKEN_INVALID", 400, "Invalid or expired reset token");

        return Ok(new { success = true });
    }

    /// <summary>POST /api/v1/auth/reset-password - Reset password with token</summary>
    [HttpPost("auth/reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        // 1. Find account by reset token
        var account = await _accounts.GetByPasswordResetTokenAsync(request.Token, ct);
        if (account == null)
            throw new AppException("AUTH_TOKEN_INVALID", 400, "Invalid or expired reset token");

        // 2. Hash new password
        var newPasswordHash = _auth.HashPassword(request.NewPassword);

        // 3. Reset password
        var success = account.ResetPassword(request.Token, newPasswordHash);
        if (!success)
            throw new AppException("AUTH_TOKEN_INVALID", 400, "Invalid or expired reset token");

        // 4. Save
        await _accounts.UpdateAsync(account, ct);
        await HttpContext.RequestServices.GetRequiredService<Admin.AccountSessionRevoker>().RevokeAllAsync(account.Id, ct);

        _logger.LogInformation("Password reset successful: {Email}", account.Email);

        return Ok(new ResetPasswordResponse(true, "Password reset successful. You can now login with your new password."));
    }

    /// <summary>POST /api/v1/auth/resend-verification - Resend verification email</summary>
    [HttpPost("auth/resend-verification")]
    public async Task<IActionResult> ResendVerification([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var account = await _accounts.GetByEmailAsync(request.Email, ct);
        if (account == null || account.IsEmailVerified)
        {
            // Don't reveal if email exists
            return Ok(new { success = true, message = "If your email is not verified, you will receive a verification link." });
        }

        // Generate new token
        account.GenerateEmailVerificationToken();
        await _accounts.UpdateAsync(account, ct);

        // Send email
        await _emailService.SendEmailVerificationAsync(
            account.Email,
            account.FullName ?? "User",
            account.EmailVerificationToken!,
            NormalizeLanguage(null),
            ct);

        return Ok(new { success = true, message = "Verification email sent." });
    }

    /// <summary>POST /api/v1/auth/profile - Update profile info (Full Name)</summary>
    [HttpPost("auth/profile")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        var traveler = await GetCurrentTravelerAsync();
        if (traveler.IsAnonymous || traveler.LinkedAccountId == null)
            return Unauthorized(new { error = "Not logged in" });

        var account = await _accounts.GetByIdAsync(traveler.LinkedAccountId.Value, ct);
        if (account == null)
            return Unauthorized(new { error = "Account not found" });

        account.UpdateFullName(request.FullName);
        await _accounts.UpdateAsync(account, ct);

        // Also issue a new JWT so the frontend can update its state if needed, or frontend can just rely on the API success
        var token = _auth.GenerateJwt(traveler.Id, account.Email, true);
        
        return Ok(new { success = true, token, message = "Profile updated successfully." });
    }

    /// <summary>POST /api/v1/auth/change-password - Change current password</summary>
    [HttpPost("auth/change-password")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var traveler = await GetCurrentTravelerAsync();
        if (traveler.IsAnonymous || traveler.LinkedAccountId == null)
            return Unauthorized(new { error = "Not logged in" });

        var account = await _accounts.GetByIdAsync(traveler.LinkedAccountId.Value, ct);
        if (account == null)
            return Unauthorized(new { error = "Account not found" });

        if (account.OAuthProvider != null)
            throw new AppException("AUTH_SOCIAL_ONLY", 400, "Cannot change password for social login accounts.");

        if (account.PasswordHash == null || !_auth.VerifyPassword(request.CurrentPassword, account.PasswordHash))
            throw new AppException("AUTH_INVALID_CREDENTIALS", 400, "Mật khẩu hiện tại không đúng.");

        var newPasswordHash = _auth.HashPassword(request.NewPassword);
        account.ChangePassword(newPasswordHash);
        await _accounts.UpdateAsync(account, ct);

        // Đổi mật khẩu ⇒ mọi phiên cũ (kể cả của kẻ tấn công) phải bị vô hiệu.
        await _refreshTokens.RevokeAllForTravelerAsync(traveler.Id, ct);

        // Cấp phiên mới cho chính thiết bị vừa đổi mật khẩu để không bị đăng xuất.
        var freshJwt = _auth.GenerateJwt(traveler.Id, account.Email, true);
        await IssueSessionAsync(traveler.Id, freshJwt, ct);

        _logger.LogInformation("Password changed; all sessions revoked for TravelerId={TravelerId}", traveler.Id);

        return Ok(new { success = true, message = "Mật khẩu đã được cập nhật thành công." });
    }

    /// <summary>GET /api/v1/auth/profile - Get profile info</summary>
    [HttpGet("auth/profile")]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var traveler = await GetCurrentTravelerAsync();
        
        _logger.LogWarning("GetProfile invoked. Traveler ID: {Id}, IsAnonymous: {IsAnonymous}, LinkedAccountId: {LinkedAccountId}", 
            traveler.Id, traveler.IsAnonymous, traveler.LinkedAccountId);

        if (traveler.IsAnonymous || traveler.LinkedAccountId == null)
        {
            _logger.LogInformation("GetProfile: Returning anonymous profile for Traveler {Id}", traveler.Id);
            return Ok(new { id = traveler.Id, isRegistered = false, fullName = "Khách", email = "" });
        }

        var account = await _accounts.GetByIdAsync(traveler.LinkedAccountId.Value, ct);
        if (account == null)
        {
            _logger.LogWarning("Returning 401 Account not found for LinkedAccountId {LinkedAccountId}", traveler.LinkedAccountId.Value);
            return Unauthorized(new { error = "Account not found" });
        }

        return Ok(new
        {
            id = traveler.Id, isRegistered = true, fullName = account.FullName, email = account.Email,
            hasPassword = account.PasswordHash != null,
            avatarUrl = account.AvatarKey is null ? null : _storage.GetPublicUrl(account.AvatarKey),
        });
    }

    // ════════════════════════════════════════════════════════════════════
    // Private Helpers
    // ════════════════════════════════════════════════════════════════════

    private bool IsProductionCookieMode => !string.Equals(
        _config["ASPNETCORE_ENVIRONMENT"], "Development", StringComparison.OrdinalIgnoreCase);

    private string? GetClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private static string NormalizeLanguage(string? lang) =>
        string.Equals(lang, "vi", StringComparison.OrdinalIgnoreCase) ? "vi" : "en";

    /// <summary>
    /// Cấp một phiên đăng nhập mới: sinh refresh token, LƯU HASH vào DB, rồi ghi 2 cookie.
    /// Đây là nơi DUY NHẤT phát hành refresh token cho luồng đăng nhập.
    /// Caller phải gọi SaveChanges thông qua repository (đã bao gồm bên trong).
    /// </summary>
    private async Task IssueSessionAsync(Guid travelerId, string jwt, CancellationToken ct)
    {
        var rawRefresh = _auth.GenerateRefreshToken();

        var entity = Domain.Entities.RefreshToken.Issue(
            travelerId,
            _auth.HashRefreshToken(rawRefresh),
            DateTime.UtcNow.AddDays(Domain.Common.Constants.RefreshTokenLifetimeDays),
            GetClientIp());

        await _refreshTokens.AddAsync(entity, ct);
        await _refreshTokens.SaveChangesAsync(ct);

        WriteAuthCookies(jwt, rawRefresh);
    }

    /// <summary>
    /// Ghi cookie access token + refresh token. C-2: đây là nơi DUY NHẤT token được gửi
    /// ra client qua cookie — không bao giờ đặt token vào URL.
    /// </summary>
    private void WriteAuthCookies(string jwt, string rawRefreshToken)
    {
        var isProduction = IsProductionCookieMode;

        Response.Cookies.Append(JwtCookieName, jwt, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddMinutes(Domain.Common.Constants.AccessTokenLifetimeMinutes),
            Path = "/"
        });

        Response.Cookies.Append(RefreshCookieName, rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddDays(Domain.Common.Constants.RefreshTokenLifetimeDays),
            Path = RefreshCookiePath
        });
    }

    /// <summary>
    /// Xoá cookie auth. Path/Secure/SameSite phải KHỚP CHÍNH XÁC lúc set,
    /// nếu không trình duyệt sẽ bỏ qua lệnh xoá.
    /// </summary>
    private void ClearAuthCookies()
    {
        var isProduction = IsProductionCookieMode;

        Response.Cookies.Delete(JwtCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Path = "/"
        });

        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Path = RefreshCookiePath
        });

        Response.Cookies.Delete("vitale_session", new CookieOptions { Path = "/" });
    }

    /// <summary>
    /// Migrates DollTokens claimed by an anonymous traveler to the user's persistent traveler.
    /// Also re-parents the UserGamificationProfile rows if present.
    /// This prevents doll loss after logout → login.
    /// </summary>
    private async Task MigrateAnonymousDataAsync(Guid fromTravelerId, Guid toTravelerId, CancellationToken ct)
    {
        if (fromTravelerId == toTravelerId) return;

        // Migrate unclaimed / claimed-but-not-used doll tokens
        var orphanedDollTokens = await _db.DollTokens
            .Where(t => t.UserId == fromTravelerId && t.RevokedAt == null)
            .ToListAsync(ct);

        if (orphanedDollTokens.Count > 0)
        {
            foreach (var token in orphanedDollTokens)
            {
                token.ReassignUser(toTravelerId);
            }
            _logger.LogInformation(
                "Migrated {Count} doll token(s) from anonymous traveler {From} to persistent traveler {To}",
                orphanedDollTokens.Count, fromTravelerId, toTravelerId);
        }

        // Migrate UserStamps that belong to the anonymous traveler
        var orphanedStamps = await _db.UserStamps
            .Where(s => s.UserId == fromTravelerId)
            .ToListAsync(ct);

        if (orphanedStamps.Count > 0)
        {
            // F-026: user_stamps.user_id là FK tới user_gamification_profiles.user_id,
            // nên traveler đích PHẢI có profile trước khi nhận tem — nếu không,
            // SaveChanges vi phạm FK và cả lượt đăng nhập lỗi 500.
            var targetProfile = await _db.UserGamificationProfiles
                .FirstOrDefaultAsync(p => p.UserId == toTravelerId, ct);
            if (targetProfile == null)
            {
                targetProfile = UserGamificationProfile.Create(toTravelerId);
                _db.UserGamificationProfiles.Add(targetProfile);
            }

            // Only migrate stamps for checkpoints the persistent traveler hasn't visited yet
            var existingCheckpointIds = await _db.UserStamps
                .Where(s => s.UserId == toTravelerId)
                .Select(s => s.CheckpointId)
                .ToHashSetAsync(ct);

            var moved = 0;
            foreach (var stamp in orphanedStamps)
            {
                if (existingCheckpointIds.Contains(stamp.CheckpointId)) continue;
                stamp.ReassignUser(toTravelerId);
                targetProfile.IncrementStamps();
                moved++;
            }
            _logger.LogInformation(
                "Migrated {Count} stamp(s) from anonymous traveler {From} to persistent traveler {To}",
                moved, fromTravelerId, toTravelerId);
        }

        await _db.SaveChangesAsync(ct);
    }
}
