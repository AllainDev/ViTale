using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

/// <summary>
/// Điều phối luồng check-in gamification bằng GPS:
/// kiểm tra toạ độ → xác định checkpoint → cộng XP → mở tem → ghi lịch sử.
/// Tầng use-case: chỉ phụ thuộc port, không biết EF Core.
/// </summary>
public class CheckinService : ICheckinService
{
    // Hằng số cũ giữ lại để không phá chỗ khác; gating thật sự dựa trên
    // Checkpoint.Radius + đệm độ chính xác GPS, tính ở dưới.
    private const int MaxCheckinRadiusMeters = 100;

    // Kinh tế XP (để tinh chỉnh phần thưởng chỉ cần sửa một chỗ):
    //   Lần đầu tới checkpoint              → BaseCheckinXp  (50 XP)
    //   Có doll cùng vùng                   → +DollBonusXp   (+100 XP)
    // → Tổng phần thưởng lần đầu kèm doll   = 150 XP.

    private readonly IGamificationProfileRepository _profiles;
    private readonly ICheckpointRepository _checkpoints;
    private readonly ICheckinRecordRepository _checkinRecords;
    private readonly IDollTokenRepository _dollTokens;
    private readonly IGamificationService _gamification;
    private readonly IGeolocationService _geo;
    private readonly ITokenService _tokenService;

    public CheckinService(
        IGamificationProfileRepository profiles,
        ICheckpointRepository checkpoints,
        ICheckinRecordRepository checkinRecords,
        IDollTokenRepository dollTokens,
        IGamificationService gamification,
        IGeolocationService geo,
        ITokenService tokenService)
    {
        _profiles = profiles;
        _checkpoints = checkpoints;
        _checkinRecords = checkinRecords;
        _dollTokens = dollTokens;
        _gamification = gamification;
        _geo = geo;
        _tokenService = tokenService;
    }

    public async Task<GamificationCheckinResult> ProcessGamificationCheckinAsync(
        Guid travelerId,
        decimal latitude,
        decimal longitude,
        double? accuracyMeters,
        Guid? checkpointId = null,
        CancellationToken ct = default)
    {
        // ── 1. Kiểm tra toạ độ GPS ───────────────────────────────────────────
        if (latitude < -90 || latitude > 90)
            return Error("Invalid latitude — must be between -90 and 90.", "INVALID_COORDS");
        if (longitude < -180 || longitude > 180)
            return Error("Invalid longitude — must be between -180 and 180.", "INVALID_COORDS");

        // ── 2. Tìm checkpoint đang hoạt động trong bán kính hiệu dụng ────────
        // Mỗi checkpoint có Radius riêng (80–500m). Bán kính hiệu dụng =
        // Radius + đệm theo độ chính xác GPS mà thiết bị báo về.
        IReadOnlyList<Checkpoint> activeCheckpoints;
        if (checkpointId.HasValue)
        {
            var one = await _checkpoints.GetByIdAsync(checkpointId.Value, ct);
            activeCheckpoints = one is { IsActive: true } ? new[] { one } : Array.Empty<Checkpoint>();
        }
        else
        {
            activeCheckpoints = await _checkpoints.GetActiveAsync(ct);
        }

        var candidates = activeCheckpoints
            .Select(c => new
            {
                Checkpoint = c,
                DistanceMeters = _geo.CalculateDistanceMeters(latitude, longitude, c.Latitude, c.Longitude),
                EffectiveRadius = accuracyMeters.HasValue
                    ? c.Radius + (int)Math.Ceiling(accuracyMeters.Value)
                    : c.Radius
            })
            .ToList();

        var nearest = candidates
            .Where(x => x.DistanceMeters <= x.EffectiveRadius)
            .OrderBy(x => x.DistanceMeters)
            .FirstOrDefault();

        if (nearest == null)
        {
            var closest = candidates.OrderBy(x => x.DistanceMeters).FirstOrDefault();
            var msg = closest != null
                ? $"No checkpoints within reach of your location. You are about {Math.Round(closest.DistanceMeters)}m from the nearest checkpoint ({closest.Checkpoint.Name}), but its radius is {closest.Checkpoint.Radius}m."
                : "No checkpoints within reach of your location.";
            return Error(msg, "OUT_OF_RANGE");
        }

        var checkpoint = nearest.Checkpoint;

        // ── 3. Xác định XP dựa trên lịch sử tem ──────────────────────────────
        var existingStamp = await _profiles.GetStampAsync(travelerId, checkpoint.Id, ct);

        bool isFirstCheckin = existingStamp == null;
        bool alreadyHasDollBonus = existingStamp?.HasDollBonus ?? false;

        var ownsDollInRegion = await _dollTokens.OwnsDollInRegionAsync(travelerId, checkpoint.RegionId, checkpoint.Region, ct);

        bool dollBonusEligible = ownsDollInRegion && !alreadyHasDollBonus;

        // ── 4. Chặn: đã nhận đủ thưởng ───────────────────────────────────────
        if (!isFirstCheckin && alreadyHasDollBonus)
            return Error("You have already checked in at this location with full rewards.", "ALREADY_COMPLETED");

        if (!isFirstCheckin && !dollBonusEligible)
            return Error("You have already checked in here and do not have a new doll bonus.", "NO_XP_AVAILABLE");

        // ── 5. Tính XP ───────────────────────────────────────────────────────
        int xpToAward = isFirstCheckin ? Domain.Constants.GamificationConstants.BaseCheckinXp : 0;
        if (dollBonusEligible) xpToAward += Domain.Constants.GamificationConstants.DollBonusXp;

        // ── 6. Cộng XP ───────────────────────────────────────────────────────
        var xpSource = dollBonusEligible && !isFirstCheckin ? XpSource.Bonus : XpSource.Checkin;
        var xpResult = await _gamification.AwardXpAsync(travelerId, xpToAward, xpSource, ct);

        // ── 7. Mở tem ────────────────────────────────────────────────────────
        await _gamification.UnlockDigitalStampAsync(travelerId, checkpoint.Id, dollBonusEligible, ct);

        // ── 8. Tăng số lần check-in ở lần đầu ────────────────────────────────
        if (isFirstCheckin)
        {
            var profile = await _profiles.GetByUserIdAsync(travelerId, ct);
            profile?.IncrementCheckins();
        }

        // ── 9. Ghi CheckinRecord ─────────────────────────────────────────────
        var record = CheckinRecord.CreateGamificationCheckin(
            userId: travelerId,
            checkpointId: checkpoint.Id,
            latitude: (double)latitude,
            longitude: (double)longitude,
            accuracy: accuracyMeters,
            xpAwarded: xpToAward,
            dollTokenId: null);

        _checkinRecords.Add(record);

        // C-6: index unique trên user_stamps(user_id, checkpoint_id) là tuyến
        // phòng thủ cuối chống double-XP khi có request đồng thời. Repository
        // dịch vi phạm ràng buộc thành ConflictException của Domain.
        try
        {
            await _profiles.SaveChangesAsync(ct);
        }
        catch (Domain.Exceptions.ConflictException)
        {
            return Error("Yêu cầu check-in đã được xử lý. Mỗi địa điểm chỉ được nhận thưởng một lần.", "ALREADY_COMPLETED");
        }

        // ── 10. Dựng kết quả ─────────────────────────────────────────────────
        return new GamificationCheckinResult
        {
            Success = true,
            CheckpointId = checkpoint.Id,
            CheckpointName = checkpoint.Name,
            CheckpointRegion = checkpoint.Region,
            StoryAssetUrl = checkpoint.StoryAssetUrl,

            XpAwarded = xpToAward,
            TotalXp = xpResult.NewXp,
            CurrentLevel = xpResult.NewLevel,
            NextLevelXp = UserGamificationProfile.CalculateXpForLevel(xpResult.NewLevel + 1),
            LeveledUp = xpResult.NewLevel > xpResult.PreviousLevel,

            IsNewStamp = isFirstCheckin,
            HasDollBonus = dollBonusEligible,

            DollName = null,
            DollRegion = ownsDollInRegion ? checkpoint.Region : null
        };
    }

    public async Task<GamificationClaimDollResult> ClaimDollAsync(
        Guid travelerId,
        string dollToken,
        CancellationToken ct = default)
    {
        var tokenResult = await _tokenService.ValidateTokenAsync(dollToken, travelerId, ct);
        if (!tokenResult.IsValid)
        {
            return new GamificationClaimDollResult
            {
                Success = false,
                ErrorMessage = tokenResult.ErrorMessage ?? "Invalid token",
                ErrorCode = "INVALID_TOKEN"
            };
        }

        var dollRegion = await _tokenService.GetDollRegionPublicAsync(tokenResult.DollId ?? Guid.Empty, ct);
        if (dollRegion == null)
        {
            return new GamificationClaimDollResult
            {
                Success = false,
                ErrorMessage = "Could not resolve region for this doll.",
                ErrorCode = "REGION_NOT_FOUND"
            };
        }

        var stampsInRegion = await _profiles.GetStampsInRegionAsync(travelerId, dollRegion, ct);

        bool retroactiveBonusAwarded = false;
        int xpAwarded = 0;

        var profile = await _profiles.GetByUserIdAsync(travelerId, ct);
        int prevLevel = profile?.CurrentLevel ?? 0;

        if (stampsInRegion.Any())
        {
            var stampToReward = stampsInRegion.FirstOrDefault(s => !s.HasDollBonus);

            if (stampToReward != null)
            {
                xpAwarded = await _gamification.AwardDollBonusXpAsync(travelerId, stampToReward.CheckpointId, ct);
                retroactiveBonusAwarded = xpAwarded > 0;
            }
        }

        profile = await _profiles.GetByUserIdAsync(travelerId, ct);

        return new GamificationClaimDollResult
        {
            Success = true,
            DollId = tokenResult.DollId,
            DollName = tokenResult.DollName,
            Region = dollRegion,
            RetroactiveBonusAwarded = retroactiveBonusAwarded,
            XpAwarded = xpAwarded,
            TotalXp = profile?.TotalXp ?? 0,
            CurrentLevel = profile?.CurrentLevel ?? 0,
            LeveledUp = profile?.CurrentLevel > prevLevel
        };
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static GamificationCheckinResult Error(string message, string code) =>
        new() { Success = false, ErrorMessage = message, ErrorCode = code };
}
