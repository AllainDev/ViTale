using Application.DTOs.Dolls;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using WebApi.Security;

namespace WebApi.Controllers;

/// <summary>
/// V10: búp bê của khách đã đăng ký (01-CONTRACTS mục D).
/// POST /api/v1/me/dolls/claim · GET /api/v1/me/dolls · PUT /api/v1/me/active-doll
/// </summary>
[Route("api/v1/me")]
public class MeController : BaseController
{
    private readonly IDollOwnershipService _svc;
    private readonly IConfiguration _config;

    public MeController(IDollOwnershipService svc, IConfiguration config)
    {
        _svc = svc;
        _config = config;
    }

    /// <summary>Khách ẩn danh (hoặc không có phiên) ⇒ 401 LOGIN_REQUIRED — không mở khoá vào phiên ẩn danh.</summary>
    private async Task<Guid> RequireRegisteredTravelerAsync()
    {
        try
        {
            var t = await GetCurrentTravelerAsync();
            if (!t.IsRegistered) throw LoginRequired();
            return t.Id;
        }
        catch (UnauthorizedException)
        {
            throw LoginRequired();
        }
    }

    private static AppException LoginRequired() =>
        new("LOGIN_REQUIRED", 401, "Sign in to unlock dolls.");

    [HttpPost("dolls/claim")]
    public async Task<IActionResult> Claim([FromBody] ClaimDollRequest req, CancellationToken ct)
    {
        var id = await RequireRegisteredTravelerAsync();
        var ipHash = ClientIpHasher.HashOrNull(HttpContext.Connection.RemoteIpAddress?.ToString(), _config);
        return Ok(await _svc.ClaimAsync(id, req.Token, ipHash, ct));
    }

    [HttpGet("dolls")]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var id = await RequireRegisteredTravelerAsync();
        return Ok(await _svc.GetMineAsync(id, ct));
    }

    [HttpPut("active-doll")]
    public async Task<IActionResult> SetActive([FromBody] SetActiveDollRequest req, CancellationToken ct)
    {
        var id = await RequireRegisteredTravelerAsync();
        await _svc.SetActiveAsync(id, req.ProductId, ct);
        return NoContent();
    }
}
