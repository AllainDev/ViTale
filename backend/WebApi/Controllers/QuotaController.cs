using Application.DTOs.Quota;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/quota")]
public class QuotaController : BaseController
{
    private readonly IQuotaService _quota;

    public QuotaController(IQuotaService quota) => _quota = quota;

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken ct)
    {
        var status = await _quota.GetStatusAsync(CurrentTraveler.Id, ct);
        return Ok(status);
    }

    /// <summary>
    /// Ephemeral greeting — Phase 1 only supports "vi".
    /// Does NOT consume quota, does NOT persist to chat history.
    /// Anonymous and authenticated users both allowed (greeting is free).
    /// </summary>
    [HttpPost("greeting")]
    public async Task<IActionResult> Greeting([FromBody] GreetingRequest? body, CancellationToken ct)
    {
        // Phase 1: only Vietnamese. Any non-"vi" language falls back to Vietnamese.
        var language = string.Equals(body?.Language, "vi", StringComparison.OrdinalIgnoreCase)
            ? "vi"
            : "vi";

        var greeting = await _quota.GenerateGreetingAsync(CurrentTraveler.Id, language, ct);
        return Ok(greeting);
    }
}