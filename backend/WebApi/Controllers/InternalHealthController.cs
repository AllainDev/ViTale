using System.Security.Cryptography;
using System.Text;
using Infrastructure.Services.Health;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>
/// V3-21: GitHub Actions gọi mỗi 10 phút (qua proxy V3-04) để đo sức khoẻ hệ thống. Header <c>X-Health-Secret</c>
/// phải khớp <c>HEALTH_SNAPSHOT_SECRET</c> (so sánh thời gian hằng); chưa đặt secret ⇒ luôn 401.
/// </summary>
[ApiController]
[Route("api/v1/internal/health")]
public class InternalHealthController(HealthSnapshotService snapshots, IConfiguration config) : ControllerBase
{
    [HttpPost("snapshot")]
    public async Task<IActionResult> Snapshot(CancellationToken ct)
    {
        var secret = config["HEALTH_SNAPSHOT_SECRET"] ?? Environment.GetEnvironmentVariable("HEALTH_SNAPSHOT_SECRET");
        var given = Request.Headers["X-Health-Secret"].ToString();
        if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(given)
            || !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(given)), SHA256.HashData(Encoding.UTF8.GetBytes(secret))))
            return Unauthorized(new { errorCode = "UNAUTHENTICATED" });
        var snap = await snapshots.RunAsync(ct);
        return Ok(new { snap.CreatedAt, snap.Overall });
    }
}
