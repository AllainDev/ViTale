using System.Security.Claims;
using System.Text.Encodings.Web;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WebApi.Middleware;

namespace WebApi.Security;

/// <summary>Scheme xác thực nhân viên bằng cookie HttpOnly `vitale_staff` (V04).</summary>
public sealed class StaffSessionAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Scheme = "StaffSession";
    public const string CookieName = "vitale_staff";
    private readonly IStaffAuthService _auth;

    public StaffSessionAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, IStaffAuthService auth) : base(options, logger, encoder) => _auth = auth;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(CookieName, out var raw) || string.IsNullOrWhiteSpace(raw))
            return AuthenticateResult.NoResult();
        var info = await _auth.ValidateSessionAsync(raw, Context.RequestAborted);
        if (info is null) return AuthenticateResult.Fail("Invalid or expired staff session.");
        var claims = new[]
        {
            new Claim(StaffClaims.StaffId, info.StaffId.ToString()),
            new Claim(StaffClaims.SessionId, info.SessionId.ToString()),
            new Claim(ClaimTypes.Name, info.Username),
            new Claim(ClaimTypes.Role, info.Role),
            new Claim(StaffClaims.MustChangePassword, info.MustChangePassword ? "1" : "0"),
        };
        var identity = new ClaimsIdentity(claims, Scheme);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        WriteAsync(401, "STAFF_UNAUTHENTICATED", "Staff sign-in required.");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        WriteAsync(403, "FORBIDDEN_ROLE", "Your role cannot access this resource.");

    private async Task WriteAsync(int status, string code, string message)
    {
        Response.StatusCode = status;
        Response.ContentType = "application/json";
        await Response.WriteAsJsonAsync(new
        {
            errorCode = code,
            error = message,
            traceId = TraceIds.Current(Context),
            timestamp = DateTime.UtcNow.ToString("o")
        });
    }
}