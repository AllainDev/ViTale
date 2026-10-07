using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WebApi.Middleware;

namespace WebApi.Security;

/// <summary>Đánh dấu endpoint được phép khi staff phải đổi mật khẩu (me, logout, change-password).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AllowWhenPasswordChangeRequiredAttribute : Attribute { }

/// <summary>Action filter: staff có MustChangePassword = true gọi endpoint KHÔNG có
/// AllowWhenPasswordChangeRequiredAttribute ⇒ trả 403 PASSWORD_CHANGE_REQUIRED.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequirePasswordChangedAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext ctx)
    {
        var meta = ctx.ActionDescriptor.EndpointMetadata;
        if (meta.OfType<AllowWhenPasswordChangeRequiredAttribute>().Any() ||
            meta.OfType<IAllowAnonymous>().Any())
            return;
        if (ctx.HttpContext.User.FindFirst(StaffClaims.MustChangePassword)?.Value == "1")
        {
            ctx.Result = new ObjectResult(new
            {
                errorCode = "PASSWORD_CHANGE_REQUIRED",
                error = "Change your password first.",
                traceId = TraceIds.Current(ctx.HttpContext),
                timestamp = DateTime.UtcNow.ToString("o")
            })
            { StatusCode = 403 };
        }
    }
}