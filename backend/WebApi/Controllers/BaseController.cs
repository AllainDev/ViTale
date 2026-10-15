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

    /// <summary>
    /// (a) + (b) — không tạo gì, không truy vấn. V4-23: traveler của JWT do <see cref="WebApi.Middleware.CurrentTravelerMiddleware"/>
    /// đọc sẵn (async, 1 lần/request); có claim <c>tid</c> mà không có traveler đó (đã bị xoá) ⇒ 401.
    /// </summary>
    private Traveler? ResolveExistingTraveler()
    {
        if (WebApi.Middleware.CurrentTravelerMiddleware.TravelerIdOf(HttpContext.User) is { } travelerId)
            return HttpContext.Items[WebApi.Middleware.CurrentTravelerMiddleware.ItemKey] is Traveler t && t.Id == travelerId
                ? t
                : throw new Domain.Exceptions.UnauthorizedException("Unauthorized. Please log in.");

        return HttpContext.Items["CurrentTraveler"] as Traveler;
    }

    /// <summary>(c) Khách chưa có phiên, không gửi JWT ⇒ tạo traveler ẩn danh 1 lần cho request này.</summary>
    private Traveler? CreateAnonymousTravelerIfNoJwt()
    {
        if (WebApi.Middleware.AnonymousIdentityMiddleware.HasJwt(HttpContext)) return null;

        var services = HttpContext.RequestServices;
        var traveler = Traveler.CreateAnonymous(services.GetRequiredService<Application.Interfaces.Services.ISecureRandomService>().GenerateAnonymousId());
        // ponytail: sync, chỉ chạy 1 lần cho khách mới; chuyển async khi đổi mọi chỗ gọi CurrentTraveler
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
