using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Infrastructure.Persistence;

namespace WebApi.Controllers;

/// <summary>V3-03: health công khai chỉ trả <c>{ status }</c> (200/503). Chi tiết DB/phiên bản ở <c>/api/v1/admin/system/health</c>.</summary>
[ApiController]
[Route("")]
public class HealthController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<HealthController> _logger;

    public HealthController(ApplicationDbContext db, ILogger<HealthController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpGet("health")]
    [HttpGet("api/v1/health")]
    public async Task<IActionResult> Health(CancellationToken ct)
    {
        try
        {
            await _db.Database.ExecuteSqlRawAsync("SELECT 1", ct);
            return Ok(new { status = "healthy" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check database connectivity failed");
            return StatusCode(503, new { status = "unhealthy" });
        }
    }
}
