using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Domain.Entities;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1")]
public abstract class BaseController : ControllerBase
{
    protected Traveler CurrentTraveler 
    {
        get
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

            return (HttpContext.Items["CurrentTraveler"] as Traveler)
                   ?? throw new Domain.Exceptions.UnauthorizedException("Unauthorized. Please log in.");
        }
    }

    /// <summary>Khách hiện tại hoặc null (không có cookie/JWT) — chat không ném 401 chung chung.</summary>
    protected Traveler? TryGetTraveler()
    {
        try { return CurrentTraveler; }
        catch (Domain.Exceptions.UnauthorizedException) { return null; }
    }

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
