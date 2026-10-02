using Application.DTOs.Staff;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using WebApi.Middleware;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/auth")]
public class StaffAuthController : StaffControllerBase
{
    private readonly IStaffAuthService _auth;
    private readonly IHostEnvironment _env;

    public StaffAuthController(IStaffAuthService auth, IHostEnvironment env)
    {
        _auth = auth;
        _env = env;
    }

    /// <summary>Bước 1: nhận username + mật khẩu. Nếu đã 2FA → trả "totp"; chưa → "enroll" + secret + otpauth uri.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] StaffLoginRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            throw new AppException("VALIDATION_ERROR", 400, "Invalid request.");
        var step = await _auth.BeginLoginAsync(req.Username, req.Password, ClientIp, ClientUa, ct);
        return Ok(step);
    }

    [HttpPost("totp")]
    [AllowAnonymous]
    public async Task<IActionResult> Totp([FromBody] StaffCodeRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ChallengeId) || string.IsNullOrWhiteSpace(req.Code))
            throw new AppException("VALIDATION_ERROR", 400, "Invalid request.");
        var issued = await _auth.CompleteTotpAsync(req.ChallengeId, req.Code, ClientIp, ClientUa, ct);
        SetSessionCookie(issued);
        return Ok(issued.Me);
    }

    [HttpPost("enroll")]
    [AllowAnonymous]
    public async Task<IActionResult> Enroll([FromBody] StaffCodeRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ChallengeId) || string.IsNullOrWhiteSpace(req.Code))
            throw new AppException("VALIDATION_ERROR", 400, "Invalid request.");
        var issued = await _auth.CompleteEnrollAsync(req.ChallengeId, req.Code, ClientIp, ClientUa, ct);
        SetSessionCookie(issued);
        return Ok(new { me = issued.Me, recoveryCodes = issued.RecoveryCodes });
    }

    [HttpGet("me")]
    [AllowWhenPasswordChangeRequired]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var info = await _auth.GetMeAsync(CurrentStaffId, CurrentSessionId, ct);
        return Ok(info);
    }

    [HttpPost("logout")]
    [AllowWhenPasswordChangeRequired]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var sessionId = CurrentSessionId;
        await _auth.LogoutAsync(sessionId, ct);
        Response.Cookies.Delete(StaffSessionAuthHandler.CookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = !(_env.IsDevelopment() && !Request.IsHttps),
            SameSite = Enum.TryParse<SameSiteMode>(Environment.GetEnvironmentVariable("STAFF_COOKIE_SAMESITE"), true, out var m)
                ? m : SameSiteMode.Lax,
            Path = "/api/v1/admin",
        });
        return NoContent();
    }

    [HttpPost("change-password")]
    [AllowWhenPasswordChangeRequired]
    public async Task<IActionResult> ChangePassword([FromBody] StaffChangePasswordRequest req, CancellationToken ct)
    {
        await _auth.ChangePasswordAsync(CurrentStaffId, CurrentSessionId,
            req.CurrentPassword, req.NewPassword, ct);
        return NoContent();
    }

    [HttpGet("sessions")]
    [AllowWhenPasswordChangeRequired]
    public async Task<IActionResult> ListSessions(CancellationToken ct)
    {
        var sessions = await _auth.ListSessionsAsync(CurrentStaffId, CurrentSessionId, ct);
        return Ok(sessions);
    }

    [HttpDelete("sessions/{sessionId:guid}")]
    [AllowWhenPasswordChangeRequired]
    public async Task<IActionResult> RevokeSession(Guid sessionId, CancellationToken ct)
    {
        await _auth.RevokeSessionAsync(CurrentStaffId, sessionId, "self-revoke", ct);
        return NoContent();
    }

    [HttpPost("recovery-codes")]
    [AllowWhenPasswordChangeRequired]
    public async Task<IActionResult> RegenerateRecoveryCodes([FromBody] StaffRecoveryRegenerateRequest req, CancellationToken ct)
    {
        var codes = await _auth.RegenerateRecoveryCodesAsync(CurrentStaffId, req.Code, ct);
        return Ok(new { recoveryCodes = codes });
    }

    private void SetSessionCookie(StaffSessionIssued issued)
    {
        var sameSite = Enum.TryParse<SameSiteMode>(Environment.GetEnvironmentVariable("STAFF_COOKIE_SAMESITE"), true, out var m)
            ? m : SameSiteMode.Lax;
        Response.Cookies.Append(StaffSessionAuthHandler.CookieName, issued.RawToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = !(_env.IsDevelopment() && !Request.IsHttps) || sameSite == SameSiteMode.None,
            SameSite = sameSite,
            Path = "/api/v1/admin",
            Expires = issued.ExpiresAt,
            IsEssential = true,
        });
    }
}