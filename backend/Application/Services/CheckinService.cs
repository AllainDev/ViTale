using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Điều phối luồng check-in gamification bằng GPS:
/// kiểm tra toạ độ → xác định checkpoint → cộng XP → mở tem → ghi lịch sử.
/// Tầng use-case: chỉ phụ thuộc port, không biết EF Core.
///
/// Đây là kiểm tra hợp lý phía server, KHÔNG chống được giả lập GPS tinh vi
/// (đúng giới hạn của web app); mục tiêu là chặn gian lận rẻ tiền và không
/// phạt oan người thật.
/// </summary>
public class CheckinService : ICheckinService
{
    private readonly IGamificationProfileRepository _profiles;
    private readonly ICheckpointRepository _checkpoints;
    private readonly ICheckinRecordRepository _checkinRecords;
    private readonly IDollTokenRepository _dollTokens;
    private readonly IGamificationService _gamification;
    private readonly IGeolocationService _geo;
    private readonly ITokenService _tokenService;
    private readonly ILogger<CheckinService> _log;

    public CheckinService(
        IGamificationProfileRepository profiles,
        ICheckpointRepository checkpoints,
        ICheckinRecordRepository checkinRecords,
        IDollTokenRepository dollTokens,
        IGamificationService gamification,
        IGeolocationService geo,
        ITokenService tokenService,
        ILogger<CheckinService> log)
    {
        _profiles = profiles;
        _checkpoints = checkpoints;
        _checkinRecords = checkinRecords;
        _dollTokens = dollTokens;
        _gamification = gamification;
        _geo = geo;
        _tokenService = tokenService;
        _log = log;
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
        if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
            return Error("Toạ độ không hợp lệ.", "INVALID_COORDS");

        // Bắt (0,0) — lỗi phổ biến của thiết bị / giả lập GPS.
        if (Math.Abs((double)latitude) < 0.0001 && Math.Abs((double)longitude) < 0.0001)
            return Error("Toạ độ không hợp lệ.", "INVALID_COORDS");

        // ── 2. Kiểm accuracyMeters ───────────────────────────────────────────
        if (accuracyMeters is not double a || double.IsNaN(a) || a <= 0)
            return Error("Toạ độ không hợp lệ.", "INVALID_COORDS");

        if (a > Domain.Constants.GamificationConstants.MaxAcceptableAccuracyMeters)
            return Error("Độ chính xác GPS chưa đủ tốt, hãy thử lại nơi thoáng.", "GPS_INACCURATE",
                new Dictionary<string, object> { ["accuracyMeters"] = Math.Round(a) });

        var buffer = Math.Min(a, Domain.Constants.GamificationConstants.MaxAccuracyBufferMeters);

        // ── 3. Tìm ứng viên checkpoint ──────────────────────────────────────
        IReadOnlyList<Checkpoint> candidatesList;
        if (checkpointId.HasValue)
        {
            var one = await _checkpoints.GetByIdAsync(checkpointId.Value, ct);
            candidatesList = one is { IsActive: true } ? new[] { one } : Array.Empty<Checkpoint>();
        }
        else
        {
            candidatesList = await _checkpoints.GetActiveAsync(ct);
        }

        var candidates = candidatesList
            .Select(c => new
            {
                Checkpoint = c,
                DistanceMeters = _geo.CalculateDistanceMeters(latitude, longitude, c.Latitude, c.Longitude)
            })
            .ToList();

        var nearest = candidates
            .Where(x => x.DistanceMeters <= x.Checkpoint.Radius + buffer)
            .OrderBy(x => x.DistanceMeters)
            .FirstOrDefault();

        if (nearest == null)
        {
            var closest = candidates.OrderBy(x => x.DistanceMeters).FirstOrDefault();
            // Đã có checkpointId mà không active/không tồn tại ⇒ không tiết lộ tên/ID.
            if (checkpointId.HasValue && closest == null)
                return Error("Bạn đang ở ngoài vùng của điểm này.", "OUT_OF_RANGE");
            if (closest == null)
                return Error("Bạn đang ở ngoài vùng của điểm này.", "OUT_OF_RANGE");
            return Error("Bạn đang ở ngoài vùng của điểm này.", "OUT_OF_RANGE",
                new Dictionary<string, object>
                {
                    ["distanceMeters"] = Math.Round(closest.DistanceMeters),
                    ["radiusMeters"] = closest.Checkpoint.Radius
                });
        }

        var checkpoint = nearest.Checkpoint;

        // ── 4. Chống di chuyển bất khả thi ───────────────────────────────────
        var last = await _checkinRecords.GetLastGpsCheckinAsync(travelerId, ct);
        if (last != null)
        {
            var dist = _geo.CalculateDistanceMeters(
                latitude, longitude,
                (decimal)last.Latitude, (decimal)last.Longitude);
            var dt = Math.Max(1, (DateTime.UtcNow - last.CheckinAt).TotalSeconds);
            if (dist >= Domain.Constants.GamificationConstants.SpeedCheckMinDistanceMeters
                && dist / dt > Domain.Constants.GamificationConstants.MaxPlausibleSpeedMps)
            {
                _log.LogWarning("Implausible movement for traveler {Id}: {Km} km in {Sec}s",
                    travelerId, Math.Round(dist / 1000), Math.Round(dt));
                return Error("Di chuyển giữa hai lần check-in không hợp lý.", "MOVING_TOO_FAST");
            }
        }

        // ── 5. Xác định XP dựa trên lịch sử tem ─────────────────────────────
        var existingStamp = await _profiles.GetStampAsync(travelerId, checkpoint.Id, ct);

        bool isFirstCheckin = existingStamp == null;
        bool alreadyHasDollBonus = existingStamp?.HasDollBonus ?? false;

        var ownsDollInRegion = await _dollTokens.OwnsDollInRegionAsync(travelerId, checkpoint.RegionId, checkpoint.Region, ct);

        bool dollBonusEligible = ownsDollInRegion && !alreadyHasDollBonus;

        // ── 6. Chặn: đã nhận đủ thưởng ─────────────────────────────────────
        if (!isFirstCheckin && alreadyHasDollBonus)
            return Error("Bạn đã nhận đủ thưởng tại điểm này.", "ALREADY_COMPLETED");

        if (!isFirstCheckin && !dollBonusEligible)
            return Error("Không còn phần thưởng mới tại điểm này.", "NO_XP_AVAILABLE");

        // ── 7. Tính & cộng XP ───────────────────────────────────────────────
        int xpToAward = isFirstCheckin ? Domain.Constants.GamificationConstants.BaseCheckinXp : 0;
        if (dollBonusEligible) xpToAward += Domain.Constants.GamificationConstants.DollBonusXp;

        var xpSource = dollBonusEligible && !isFirstCheckin ? XpSource.Bonus : XpSource.Checkin;
        var xpResult = await _gamification.AwardXpAsync(travelerId, xpToAward, xpSource, ct);

        // ── 8. Mở tem ───────────────────────────────────────────────────────
        await _gamification.UnlockDigitalStampAsync(travelerId, checkpoint.Id, dollBonusEligible, ct);

        // ── 9. Tăng số lần check-in ở lần đầu ───────────────────────────────
        if (isFirstCheckin)
        {
            var profile = await _profiles.GetByUserIdAsync(travelerId, ct);
            profile?.IncrementCheckins();
        }

        // ── 10. Ghi CheckinRecord ───────────────────────────────────────────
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

        // ── 11. Dựng kết quả ────────────────────────────────────────────────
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

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static GamificationCheckinResult Error(string message, string code,
        IReadOnlyDictionary<string, object>? details = null) =>
        new() { Success = false, ErrorMessage = message, ErrorCode = code, ErrorDetails = details };
}