using Application.DTOs.Dolls;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// V10: mở khoá búp bê bằng QR, danh sách búp bê của khách, búp bê đang chọn.
/// Adapter dùng EF trực tiếp (như <see cref="TokenService"/>, F-002).
/// </summary>
public class DollOwnershipService : IDollOwnershipService
{
    private const int MaxTokenLength = 128;
    private const int FailureWindowHours = 1;
    private const int FailureLimit = 10;

    private readonly ApplicationDbContext _db;
    private readonly ITokenService _tokens;
    private readonly IGamificationService _gamification;
    private readonly ILogger<DollOwnershipService> _logger;

    public DollOwnershipService(
        ApplicationDbContext db,
        ITokenService tokens,
        IGamificationService gamification,
        ILogger<DollOwnershipService> logger)
    {
        _db = db;
        _tokens = tokens;
        _gamification = gamification;
        _logger = logger;
    }

    public async Task<ClaimDollResponse> ClaimAsync(Guid travelerId, string rawToken, string? clientIp, CancellationToken ct)
    {
        // V27 §7: chống dò mã — phân vùng theo (IP hash, travelerId) để nhiều traveler cùng IP
        // không khoá lẫn nhau; test song song dùng traveler khác nhau cũng không va.
        var ipKey = string.IsNullOrEmpty(clientIp) ? "_anon" : clientIp;
        var partition = $"{ipKey}|{travelerId:N}";
        {
            var fails = await _db.ClaimFailures
                .Where(c => c.IpHash == partition && c.CreatedAt > DateTime.UtcNow.AddHours(-FailureWindowHours))
                .CountAsync(ct);
            if (fails >= FailureLimit)
            {
                throw new AppException(
                    "CLAIM_TEMPORARILY_BLOCKED",
                    429,
                    "Too many failed attempts. Try again later.",
                    new Dictionary<string, object> { ["retryAfterSeconds"] = FailureWindowHours * 3600 });
            }
        }
        // 1. Chuẩn hoá + kiểm chữ ký trước khi chạm DB.
        var token = (rawToken ?? string.Empty).Trim().ToUpperInvariant();
        if (token.Length == 0 || token.Length > MaxTokenLength || !_tokens.HasValidSignature(token))
            await RecordFailureAsync(clientIp, "invalid_format", travelerId, ct);
        if (token.Length == 0 || token.Length > MaxTokenLength || !_tokens.HasValidSignature(token))
            throw InvalidToken();

        // 2. Không phân biệt "không tồn tại" với "sai" — chống dò mã.
        var entity = await TokensWithDoll()
            .FirstOrDefaultAsync(t => t.Token == token, ct);
        if (entity is null) await RecordFailureAsync(clientIp, "not_found", travelerId, ct);
        if (entity is null) throw InvalidToken();

        var traveler = await _db.Travelers.FirstAsync(t => t.Id == travelerId, ct);

        // 3. Trạng thái mã.
        switch (entity.StatusAt(DateTime.UtcNow))
        {
            case DollTokenStatus.Revoked:
                throw new AppException("TOKEN_REVOKED", 410, "This QR code has been revoked.");
            case DollTokenStatus.Claimed:
                if (entity.UserId != travelerId)
                    throw ClaimedByOther();
                traveler.SetActiveDoll(entity.DollId);
                await _db.SaveChangesAsync(ct);
                return new ClaimDollResponse(true, Map(entity), 0);
            case DollTokenStatus.Expired:
                throw new AppException("TOKEN_EXPIRED", 410, "This QR code has expired.");
        }

        // 4. Kiểm model TRƯỚC khi mở khoá — búp bê chưa có model thì không claim.
        var doll = entity.Doll!;
        if (doll.Model is not { IsDeleted: false, HasFile: true })
            throw new AppException("DOLL_NOT_READY", 409, "This doll is not ready yet.");

        // 5. Mở khoá + đặt búp bê đang chọn; RowVersion chặn hai claim song song.
        // row_version không tự sinh (ValueGeneratedNever) ⇒ phải gán giá trị mới, nếu không
        // UPDATE … WHERE row_version = <cũ> luôn khớp và claim sau ghi đè claim trước (FINDINGS V-006).
        entity.Claim(travelerId);
        _db.Entry(entity).Property(t => t.RowVersion).CurrentValue = Guid.NewGuid().ToByteArray();
        traveler.SetActiveDoll(doll.Id);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            var winner = await TokensWithDoll().AsNoTracking().FirstAsync(t => t.Id == entity.Id, ct);
            if (winner.UserId != travelerId)
                throw ClaimedByOther();
            return new ClaimDollResponse(true, Map(winner), 0);
        }

        // 6. Thưởng hồi tố: đã có tem ở vùng của búp bê mà chưa nhận thưởng búp bê.
        var bonus = 0;
        var stampCheckpointId = await _db.UserStamps
            .Where(s => s.UserId == travelerId && !s.HasDollBonus)
            .Join(_db.Checkpoints, s => s.CheckpointId, c => c.Id, (s, c) => new { s.CheckpointId, c.RegionId, c.Region })
            .Where(x => (x.RegionId != null && x.RegionId == doll.RegionId) || x.Region == doll.Region)
            .Select(x => (Guid?)x.CheckpointId)
            .FirstOrDefaultAsync(ct);
        if (stampCheckpointId.HasValue)
            bonus = await _gamification.AwardDollBonusXpAsync(travelerId, stampCheckpointId.Value, ct);

        // 7. Không log chuỗi mã.
        _logger.LogInformation("Doll {ProductId} claimed by traveler {TravelerId}", doll.Id, travelerId);

        return new ClaimDollResponse(false, Map(entity), bonus);
    }

    public async Task<MyDollsResponse> GetMineAsync(Guid travelerId, CancellationToken ct)
    {
        var owned = await TokensWithDoll()
            .AsNoTracking()
            .Where(t => t.UserId == travelerId && t.RevokedAt == null && t.ClaimedAt != null)
            .ToListAsync(ct);

        var dolls = owned
            .GroupBy(t => t.DollId)
            .Select(g => g.OrderBy(t => t.ClaimedAt).First())
            .OrderBy(t => t.ClaimedAt)
            .Select(Map)
            .ToList();

        var activeDollId = await _db.Travelers
            .Where(t => t.Id == travelerId)
            .Select(t => t.ActiveDollId)
            .FirstOrDefaultAsync(ct);

        var active = activeDollId.HasValue && dolls.Any(d => d.ProductId == activeDollId.Value)
            ? activeDollId
            : dolls.LastOrDefault()?.ProductId;

        return new MyDollsResponse(active, dolls);
    }

    public async Task SetActiveAsync(Guid travelerId, Guid productId, CancellationToken ct)
    {
        var owns = await _db.DollTokens.AnyAsync(t =>
            t.UserId == travelerId && t.DollId == productId && t.RevokedAt == null && t.ClaimedAt != null, ct);
        if (!owns)
            throw new AppException("DOLL_NOT_OWNED", 403, "You do not own this doll.");

        var traveler = await _db.Travelers.FirstAsync(t => t.Id == travelerId, ct);
        traveler.SetActiveDoll(productId);
        await _db.SaveChangesAsync(ct);
    }

    private IQueryable<DollToken> TokensWithDoll() =>
        _db.DollTokens
            .Include(t => t.Doll).ThenInclude(p => p!.Model)
            .Include(t => t.Doll).ThenInclude(p => p!.Images);

    private async Task RecordFailureAsync(string? ipHash, string reason, Guid travelerId, CancellationToken ct)
    {
        var ipKey = string.IsNullOrEmpty(ipHash) ? "_anon" : ipHash;
        var key = $"{ipKey}|{travelerId:N}";
        _db.ClaimFailures.Add(ClaimFailure.Create(key, reason));
        // Đợi save để đếm lần sau phản ánh đúng — race tối đa = 1 hit nhưng chấp nhận được.
        await _db.SaveChangesAsync(ct);
    }

    private static OwnedDollDto Map(DollToken token)
    {
        var doll = token.Doll!;
        var model = doll.Model;
        return new OwnedDollDto(
            doll.Id,
            doll.Slug,
            doll.Name,
            doll.NameVi,
            doll.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).FirstOrDefault() ?? doll.ImageUrl,
            token.ClaimedAt!.Value,
            model is { IsDeleted: false, HasFile: true }
                ? new OwnedDollModelDto(model.ModelUrl, model.ModelScale, model.ModelPositionY)
                : null);
    }

    private static AppException InvalidToken() =>
        new("TOKEN_INVALID", 400, "Invalid QR code.");

    private static AppException ClaimedByOther() =>
        new("TOKEN_CLAIMED_BY_OTHER", 409, "This QR code belongs to another account.");
}
