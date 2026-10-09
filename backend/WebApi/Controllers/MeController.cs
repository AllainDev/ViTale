using Application.DTOs.Dolls;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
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
    private readonly ApplicationDbContext _db;

    public MeController(IDollOwnershipService svc, IConfiguration config, ApplicationDbContext db)
    {
        _svc = svc;
        _config = config;
        _db = db;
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

    /// <summary>
    /// V3-15: "Phiếu yêu cầu của tôi" — phiếu gửi từ mọi traveler gắn với tài khoản, hoặc gửi bằng email của tài khoản
    /// (email đã xác minh). 20 phiếu mới nhất; không trả nội dung tin nhắn/ghi chú nội bộ.
    /// </summary>
    [HttpGet("requests")]
    public async Task<IActionResult> MyRequests(CancellationToken ct)
    {
        await RequireRegisteredTravelerAsync();
        var accountId = CurrentTraveler.LinkedAccountId!.Value;
        var email = await _db.PassportAccounts.Where(a => a.Id == accountId).Select(a => a.Email).FirstAsync(ct);
        var travelerIds = _db.Travelers.Where(t => t.LinkedAccountId == accountId).Select(t => t.Id);
        var rows = await _db.CustomerRequests.AsNoTracking()
            .Where(r => (r.TravelerId != null && travelerIds.Contains(r.TravelerId.Value)) || r.Email == email)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .Select(r => new { r.Code, Type = r.Type.ToString(), Status = r.Status.ToString(), r.CreatedAt, r.UpdatedAt })
            .ToListAsync(ct);
        return Ok(rows);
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
