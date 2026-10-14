using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Domain.Entities;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1")]
public abstract class BaseController : ControllerBase
{
    /// <summary>
    /// Traveler của request: (a) claim <c>tid</c> của JWT; (b) cookie phiên ẩn danh (middleware đã gắn);
    /// (c) request KHÔNG gửi JWT nào ⇒ V4-06: tạo traveler ẩn danh ngay lúc endpoint cần + đặt cookie;
    /// (d) còn lại (JWT hết hạn/sai) ⇒ 401 để FE tự gọi /auth/refresh.
    /// </summary>
    protected Traveler CurrentTraveler =>
        ResolveExistingTraveler() ?? CreateAnonymousTravelerIfNoJwt()
        ?? throw new Domain.Exceptions.UnauthorizedException("Unauthorized. Please log in.");

    /// <summary>(a) + (b) — không tạo gì.</summary>
    private Traveler? ResolveExistingTraveler()
    {
        var logger = HttpContext.RequestServices.GetService<ILogger<BaseController>>();

        var travelerIdClaim = HttpContext.User.Claims.FirstOrDefault(c => c.Type == "tid" || c.Type == "http://schemas.microsoft.com/identity/claims/tenantid")?.Value;
        if (Guid.TryParse(travelerIdClaim, out var travelerId))
        {
            // H-1: Use Debug level — this fires on every authenticated request and would spam production logs at Warning.
            logger?.LogDebug("BaseController: resolving JWT Traveler tid={Tid}", travelerId);
            var repo = HttpContext.RequestServices.GetRequiredService<Application.Interfaces.Repositories.ITravelerRepository>();
            var traveler = repo.GetByIdAsync(travelerId).GetAwaiter().GetResult();
            if (traveler != null)
                return traveler;

            // This IS unusual — JWT is valid but traveler row is missing. Keep Warning.
            logger?.LogWarning("BaseController: JWT tid={Tid} has no matching Traveler row!", travelerId);
        }
        else
        {
            // H-1: Use Debug level — anonymous requests legitimately have no tid claim.
            logger?.LogDebug("BaseController: no tid claim found, falling back to cookie session");
        }

        return HttpContext.Items["CurrentTraveler"] as Traveler;
    }

    /// <summary>(c) Khách chưa có phiên, không gửi JWT ⇒ tạo traveler ẩn danh 1 lần cho request này.</summary>
    private Traveler? CreateAnonymousTravelerIfNoJwt()
    {
        if (WebApi.Middleware.AnonymousIdentityMiddleware.HasJwt(HttpContext)) return null;

        var services = HttpContext.RequestServices;
        var traveler = Traveler.CreateAnonymous(services.GetRequiredService<Application.Interfaces.Services.ISecureRandomService>().GenerateAnonymousId());
        services.GetRequiredService<Application.Interfaces.Repositories.ITravelerRepository>()
            .CreateAsync(traveler, HttpContext.RequestAborted).GetAwaiter().GetResult();
        WebApi.Middleware.AnonymousIdentityMiddleware.WriteSessionCookie(HttpContext, traveler.Id);
        HttpContext.Items["CurrentTraveler"] = traveler; // lần gọi sau trong cùng request dùng lại
        services.GetService<ILogger<BaseController>>()?.LogInformation("New anonymous traveler created: {TravelerId}", traveler.Id);
        return traveler;
    }

    /// <summary>Khách hiện tại hoặc null (không có cookie/JWT) — KHÔNG tạo traveler mới (V4-06); chat khách vẫn chạy guest_demo.</summary>
    protected Traveler? TryGetTraveler() => ResolveExistingTraveler();

    /// <summary>IP client đã băm — đếm lượt chat của khách chưa đăng nhập.</summary>
    protected string? ClientIpHash() => WebApi.Security.ClientIpHasher.HashOrNull(
        HttpContext.Connection.RemoteIpAddress?.ToString(),
        HttpContext.RequestServices.GetRequiredService<IConfiguration>());

    /// <summary>
    /// Async compatibility shim — wraps the synchronous <see cref="CurrentTraveler"/> property.
    /// Prefer <c>CurrentTraveler</c> in new code.
    /// </summary>
    protected Task<Traveler> GetCurrentTravelerAsync() => Task.FromResult(CurrentTraveler);
}
