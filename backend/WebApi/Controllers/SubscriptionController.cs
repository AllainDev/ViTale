using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/subscription")]
public class SubscriptionController : BaseController
{
    private readonly ISubscriptionService _sub;

    public SubscriptionController(ISubscriptionService sub) => _sub = sub;

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken ct)
    {
        var status = await _sub.GetLatestAsync(CurrentTraveler.Id, ct);
        return Ok(status);
    }

    [HttpPost("cancel")]
    public async Task<IActionResult> Cancel(CancellationToken ct)
    {
        await _sub.CancelAsync(CurrentTraveler.Id, ct);
        return NoContent();
    }
}