using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

/// <summary>Base cho mọi controller nhân viên: yêu cầu phiên hợp lệ + đã đổi mật khẩu (trừ endpoint đánh AllowWhenPasswordChangeRequired).</summary>
[ApiController]
[Authorize(Policy = StaffPolicies.AnyStaff)]
[RequirePasswordChanged]
public abstract class StaffControllerBase : ControllerBase
{
    protected Guid CurrentStaffId =>
        Guid.Parse(User.FindFirstValue(StaffClaims.StaffId)
            ?? throw new InvalidOperationException("Missing staff id claim."));

    protected Guid CurrentSessionId =>
        Guid.Parse(User.FindFirstValue(StaffClaims.SessionId)
            ?? throw new InvalidOperationException("Missing session id claim."));

    protected string? ClientIp =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    protected string? ClientUa =>
        Request.Headers.UserAgent.ToString();
}