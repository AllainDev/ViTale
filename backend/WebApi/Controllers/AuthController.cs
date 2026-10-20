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
    private readonly IOAuthSignInService _oauthSignIn;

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
        Application.Interfaces.Services.IStorageService storage,
        IOAuthSignInService oauthSignIn)
    {
        _storage = storage;
        _oauthSignIn = oauthSignIn;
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
        // V4-02: provider lạ trước đây ném lỗi 500 trong Challenge.
        var scheme = Enum.GetNames<OAuthProvider>().FirstOrDefault(n => n.Equals(provider, StringComparison.OrdinalIgnoreCase));
        if (scheme is null)
            return Redirect($"{_config["FrontendUrl"] ?? "http://localhost:3000"}/auth/callback?error=auth_failed");

        var properties = new Microsoft.AspNetCore.Authentication.AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(Callback))
        };
        return Challenge(properties, scheme);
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

        // V4-02: Google gửi email_verified ("True"/"False"); Facebook không gửi ⇒ null = coi như đã xác minh.
        var emailVerifiedClaim = claims.FirstOrDefault(c => c.Type == "email_verified")?.Value;
        bool? emailVerified = emailVerifiedClaim is null ? null : string.Equals(emailVerifiedClaim, "true", StringComparison.OrdinalIgnoreCase);

        PassportAccount account;
        Traveler traveler;
        try
        {
            (account, traveler) = await _oauthSignIn.ResolveAsync(
                new OAuthIdentity(provider, oAuthUserId, email, emailVerified, name), await GetCurrentTravelerAsync(), ct);
        }
        catch (AppException ex) when (ex.Code is "OAUTH_EMAIL_REQUIRED" or "OAUTH_EMAIL_UNVERIFIED")
        {
            await HttpContext.SignOutAsync(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
            var code = ex.Code == "OAUTH_EMAIL_REQUIRED" ? "email_required" : "email_unverified";
            return Redirect($"{frontendUrl}/auth/callback?error={code}");
        }

        var jwt = _auth.GenerateJwt(traveler.Id, account.Email, true);
        await IssueSessionAsync(traveler.Id, jwt, ct);
        // L3: bỏ cookie ngoài ngay khi đã có phiên của mình ⇒ gọi lại /auth/callback không ra phiên mới.
        await HttpContext.SignOutAsync(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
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

        return Ok(new RefreshTokenResponse(DateTime.UtcNow.AddMinutes(Domain.Common.Constants.AccessTokenLifetimeMinutes)));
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
            throw new AppException("AUTH_EMAIL_INVALID", 400, "Invalid email format or disposable email not allowed");

        // 2. Check if email domain is valid (DNS MX check)
        var isValidDomain = await _emailValidation.IsValidEmailDomainAsync(request.Email, ct);
        if (!isValidDomain)
            throw new AppException("AUTH_EMAIL_DOMAIN_INVALID", 400, "Email domain does not exist");

        // 3. Check if email already exists
        var existingAccount = await _accounts.GetByEmailAsync(request.Email, ct);
        if (existingAccount != null)
            throw new AppException("AUTH_EMAIL_TAKEN", 409, "Email already registered");

        // 4. Hash password
        var passwordHash = _auth.HashPassword(request.Password);

        // 5. Create account
        var account = PassportAccount.CreateWithEmailPassword(request.Email, passwordHash, request.FullName);
        var verificationToken = account.GenerateEmailVerificationToken(); // V4-26: token gốc chỉ đi trong thư
        await _accounts.CreateAsync(account, ct);

        // 6. Link to current traveler or create new traveler
        var traveler = await GetCurrentTravelerAsync();
        if (traveler.IsAnonymous)
        {
            traveler.LinkAccount(account.Id);
            await _travelers.UpdateAsync(traveler, ct);
        }

        // 7. Send verification email — V4-13: tối đa 3 thư/địa chỉ/24 giờ; bị chặn ⇒ không gửi, phản hồi giữ nguyên.
        var throttle = HttpContext.RequestServices.GetRequiredService<Infrastructure.Services.EmailRecipientThrottle>();
        if (await throttle.TryAcquireAsync(request.Email, ct))
        {
            var emailSent = await _emailService.SendEmailVerificationAsync(
                request.Email,
                verificationToken,
                NormalizeLanguage(request.Language),
                ct);

            if (!emailSent)
            {
                _logger.LogWarning("Failed to send verification email for account {AccountId}", account.Id);
            }
        }
        else _logger.LogWarning("Verification email throttled");

        _logger.LogInformation("New account registered: {AccountId}", account.Id);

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
                await _oauthSignIn.MigrateAnonymousDataAsync(currentTraveler.Id, existingTraveler.Id, ct);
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

        // V4-24 (L1): JWT chỉ trong cookie HttpOnly (IssueSessionAsync), không trả trong body.
        return Ok(new
        {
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
        await _emailService.SendWelcomeEmailAsync(account.Email, NormalizeLanguage(null), ct);

        _logger.LogInformation("Email verified: {AccountId}", account.Id);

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
            _logger.LogWarning("Password reset requested for non-existent email");
            return Ok(new ForgotPasswordResponse(true, successMessage));
        }

        // 2. Check if account is locked
        if (account.IsLocked)
        {
            _logger.LogWarning("Password reset requested for locked account {AccountId}", account.Id);
            return Ok(new ForgotPasswordResponse(true, successMessage));
        }

        // FINDINGS V4-008: đếm theo địa chỉ nhận như thư xác minh — hết lượt ⇒ trả như đã gửi, giữ token cũ (link đã gửi vẫn dùng được).
        var throttle = HttpContext.RequestServices.GetRequiredService<Infrastructure.Services.EmailRecipientThrottle>();
        if (!await throttle.TryAcquireAsync(account.Email, ct))
        {
            _logger.LogWarning("Password reset email throttled");
            return Ok(new ForgotPasswordResponse(true, successMessage));
        }

        // 3. Generate reset token
        var resetToken = account.GeneratePasswordResetToken();
        await _accounts.UpdateAsync(account, ct);

        // 4. Send reset email
        var emailSent = await _emailService.SendPasswordResetAsync(
            account.Email,
            resetToken,
            NormalizeLanguage(null),
            ct);

        if (!emailSent)
        {
            _logger.LogError("Failed to send password reset email for account {AccountId}", account.Id);
        }

        _logger.LogInformation("Password reset requested: {AccountId}", account.Id);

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

        _logger.LogInformation("Password reset successful: {AccountId}", account.Id);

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

        // V4-13: hết lượt thư cho địa chỉ này ⇒ trả như đã gửi, KHÔNG tạo token mới (link đã gửi vẫn dùng được).
        var throttle = HttpContext.RequestServices.GetRequiredService<Infrastructure.Services.EmailRecipientThrottle>();
        if (!await throttle.TryAcquireAsync(account.Email, ct))
        {
            _logger.LogWarning("Verification email throttled");
            return Ok(new { success = true, message = "Verification email sent." });
        }

        // Generate new token
        var verificationToken = account.GenerateEmailVerificationToken();
        await _accounts.UpdateAsync(account, ct);

        // Send email
        await _emailService.SendEmailVerificationAsync(
            account.Email,
            verificationToken,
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
        // V4-06: trang nào cũng gọi endpoint này ⇒ khách chưa có phiên nhận hồ sơ khách, KHÔNG tạo traveler.
        // Có gửi JWT (hết hạn/sai) thì vẫn 401 như cũ để FE tự refresh.
        var traveler = TryGetTraveler();
        if (traveler is null && !WebApi.Middleware.AnonymousIdentityMiddleware.HasJwt(HttpContext))
            return Ok(new { id = (Guid?)null, isRegistered = false, fullName = "Khách", email = "" });
        traveler ??= CurrentTraveler;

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

    // V4-08: theo môi trường host (không đọc biến ASPNETCORE_ENVIRONMENT thô) — Development ⇒ http://localhost, không Secure.
    private bool IsProductionCookieMode =>
        !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();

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
            SameSite = SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddMinutes(Domain.Common.Constants.AccessTokenLifetimeMinutes),
            Path = "/"
        });

        Response.Cookies.Append(RefreshCookieName, rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = SameSiteMode.Lax,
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
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = SameSiteMode.Lax,
            Path = RefreshCookiePath
        });

        // V4-08: cùng Domain như lúc ghi (AnonymousIdentityMiddleware.WriteSessionCookie), nếu không trình duyệt bỏ qua lệnh xoá.
        var sessionDomain = Environment.GetEnvironmentVariable("COOKIE_DOMAIN") ?? "localhost";
        Response.Cookies.Delete("vitale_session", new CookieOptions
        {
            Path = "/",
            Domain = sessionDomain.Equals("localhost", StringComparison.OrdinalIgnoreCase) ? null : sessionDomain,
        });
        // V4-02 (L3): cookie ngoài của Google/Facebook (scheme Cookies mặc định).
        Response.Cookies.Delete(".AspNetCore.Cookies", new CookieOptions { Path = "/" });
    }
}
