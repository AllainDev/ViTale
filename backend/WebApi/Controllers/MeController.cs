using Application.DTOs.Dolls;
using Application.Interfaces.Services;
using Domain.Common;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Infrastructure.Services.Payments;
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
    private readonly IStorageService _storage;
    private readonly ILogger<MeController> _log;

    public MeController(IDollOwnershipService svc, IConfiguration config, ApplicationDbContext db,
        IStorageService storage, ILogger<MeController> log)
    {
        _svc = svc;
        _config = config;
        _db = db;
        _storage = storage;
        _log = log;
    }

    // ── Ảnh đại diện: mỗi tài khoản 1 ảnh trên R2. Trình duyệt đã cắt vuông 256 px trước khi gửi. ──
    private const int MaxAvatarBytes = 512 * 1024;
    private static readonly string[] AvatarExts = { ".webp", ".png", ".jpg" };

    private async Task<Domain.Entities.PassportAccount> RequireAccountAsync(CancellationToken ct)
    {
        var t = await GetCurrentTravelerAsync();
        if (!t.IsRegistered || t.LinkedAccountId is null) throw new AppException("LOGIN_REQUIRED", 401, "Sign in first.");
        return await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == t.LinkedAccountId, ct)
            ?? throw new AppException("LOGIN_REQUIRED", 401, "Sign in first.");
    }

    /// <summary>Đổi ảnh: lưu ảnh mới + cập nhật DB TRƯỚC, rồi mới xoá ảnh cũ (lỗi giữa chừng không mất ảnh).</summary>
    [HttpPost("avatar")]
    [RequestSizeLimit(MaxAvatarBytes + 16 * 1024)]
    public async Task<IActionResult> UploadAvatar(IFormFile? file, CancellationToken ct)
    {
        var account = await RequireAccountAsync(ct);
        if (file is null || file.Length == 0 || file.Length > MaxAvatarBytes)
            throw new AppException("AVATAR_INVALID", 400, "Image must be PNG, JPEG or WebP, up to 512 KB.");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        // Nhận dạng theo magic bytes, không tin tên/Content-Type do client gửi.
        var (ext, contentType) = AvatarExts
            .Select(e => (e, r: FileValidator.ValidateImage(bytes, "avatar" + e)))
            .Where(x => x.r.IsSuccess).Select(x => (x.e, x.r.Value!)).FirstOrDefault();
        if (ext is null) throw new AppException("AVATAR_INVALID", 400, "Image must be PNG, JPEG or WebP, up to 512 KB.");

        var key = $"avatars/{account.Id:N}/{Guid.CreateVersion7():N}{ext}";
        var url = await _storage.UploadAsync(bytes, key, contentType, ct)
            ?? throw new AppException("STORAGE_NOT_CONFIGURED", 503, "Storage is not configured.");
        var old = account.SetAvatar(key);
        await _db.SaveChangesAsync(ct);
        await DeleteQuietlyAsync(old);
        return Ok(new { avatarUrl = url });
    }

    [HttpDelete("avatar")]
    public async Task<IActionResult> DeleteAvatar(CancellationToken ct)
    {
        var account = await RequireAccountAsync(ct);
        var old = account.SetAvatar(null);
        await _db.SaveChangesAsync(ct);
        await DeleteQuietlyAsync(old);
        return NoContent();
    }

    private async Task DeleteQuietlyAsync(string? key)
    {
        if (key is null) return;
        try { await _storage.DeleteAsync(key); }
        catch (Exception ex) { _log.LogWarning(ex, "Avatar delete failed for {Key} (object left orphaned)", key); }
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
        var res = await _svc.GetMineAsync(id, ct);
        // V4-17: có búp bê QR ⇒ không hiện bản online (D5). Không gộp vào GetMineAsync — hàm đó chạy ở mỗi câu chat.
        return Ok(res.Dolls.Count > 0 ? res : res with
        {
            OnlinePass = await HttpContext.RequestServices.GetRequiredService<PaymentService>().GetOnlinePassAsync(id, ct),
        });
    }

    [HttpPut("active-doll")]
    public async Task<IActionResult> SetActive([FromBody] SetActiveDollRequest req, CancellationToken ct)
    {
        var id = await RequireRegisteredTravelerAsync();
        await _svc.SetActiveAsync(id, req.ProductId, ct);
        return NoContent();
    }
}
