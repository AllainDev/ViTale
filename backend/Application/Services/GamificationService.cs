using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.ValueObjects;

namespace Application.Services;

/// <summary>
/// Cộng XP, thăng cấp, quản lý tem số và thưởng doll hồi tố.
/// Tầng use-case: chỉ phụ thuộc vào port, không biết EF Core.
/// </summary>
public class GamificationService : IGamificationService
{
    private readonly IGamificationProfileRepository _profiles;
    private readonly ICheckpointRepository _checkpoints;

    public GamificationService(
        IGamificationProfileRepository profiles,
        ICheckpointRepository checkpoints)
    {
        _profiles = profiles;
        _checkpoints = checkpoints;
    }

    // ── AwardXpAsync ──────────────────────────────────────────────────────────

    public async Task<XpAwardResult> AwardXpAsync(
        Guid userId, int xpAmount, XpSource source, CancellationToken ct = default)
    {
        var profile = await GetOrCreateProfileAsync(userId, ct);

        var prevXp = profile.TotalXp;
        var prevLevel = profile.CurrentLevel;

        profile.AddXp(xpAmount, source);

        var levelUpResult = profile.CheckLevelUp();

        return new XpAwardResult
        {
            PreviousXp = prevXp,
            NewXp = profile.TotalXp,
            PreviousLevel = prevLevel,
            NewLevel = profile.CurrentLevel,
            UnlockedVouchers = levelUpResult.Rewards?.ToList() ?? new()
        };
    }

    // ── CheckAndProcessLevelUpAsync ───────────────────────────────────────────

    public async Task<LevelUpResult> CheckAndProcessLevelUpAsync(
        Guid userId, CancellationToken ct = default)
    {
        var profile = await GetOrCreateProfileAsync(userId, ct);

        var result = profile.CheckLevelUp();

        if (result.LeveledUp)
            await _profiles.SaveChangesAsync(ct);

        return result;
    }

    // ── UnlockDigitalStampAsync ───────────────────────────────────────────────

    public async Task<StampUnlockResult> UnlockDigitalStampAsync(
        Guid userId, Guid checkpointId, bool hasDollBonus = false, CancellationToken ct = default)
    {
        var profile = await _profiles.GetByUserIdWithStampsAsync(userId, ct);

        if (profile == null)
        {
            profile = UserGamificationProfile.Create(userId);
            _profiles.Add(profile);
        }

        var existing = profile.Stamps.FirstOrDefault(s => s.CheckpointId == checkpointId);
        var isNew = existing == null;

        if (isNew)
        {
            var stamp = UserStamp.Create(userId, checkpointId, hasDollBonus);
            // H-4: chỉ Add MỘT lần — profile.Stamps đã được EF theo dõi.
            profile.Stamps.Add(stamp);
            profile.IncrementStamps();
        }
        else if (hasDollBonus && !existing!.HasDollBonus)
        {
            existing.MarkDollBonusAcquired();
        }

        var names = await _checkpoints.GetNamesByIdsAsync(new[] { checkpointId }, ct);
        var checkpointName = names.TryGetValue(checkpointId, out var n) ? n : null;

        return new StampUnlockResult
        {
            IsNew = isNew,
            CheckpointId = checkpointId,
            CheckpointName = checkpointName,
            UnlockedAt = DateTime.UtcNow,
            UnlockedStamps = new List<UserStampInfo>
            {
                new UserStampInfo
                {
                    CheckpointId = checkpointId,
                    CheckpointName = checkpointName,
                    UnlockedAt = DateTime.UtcNow
                }
            }
        };
    }

    // ── AwardDollBonusXpAsync ─────────────────────────────────────────────────

    public async Task<int> AwardDollBonusXpAsync(
        Guid userId, Guid checkpointId, CancellationToken ct = default)
    {
        var stamp = await _profiles.GetStampAsync(userId, checkpointId, ct);

        if (stamp == null || stamp.HasDollBonus)
            return 0;

        var profile = await GetOrCreateProfileAsync(userId, ct);

        stamp.MarkDollBonusAcquired();
        profile.AddXp(Domain.Constants.GamificationConstants.DollBonusXp, XpSource.Bonus);
        profile.CheckLevelUp();

        await _profiles.SaveChangesAsync(ct);

        return Domain.Constants.GamificationConstants.DollBonusXp;
    }

    // ── GetUserGamificationStatusAsync ────────────────────────────────────────

    public async Task<GamificationStatus> GetUserGamificationStatusAsync(
        Guid userId, CancellationToken ct = default)
    {
        var profile = await _profiles.GetByUserIdWithStampsReadOnlyAsync(userId, ct);

        if (profile == null)
        {
            return new GamificationStatus
            {
                TotalXp = 0,
                CurrentLevel = 0,
                CheckinsCount = 0,
                StampsUnlocked = 0,
                BadgesEarned = 0,
                NextLevelXp = UserGamificationProfile.CalculateXpForLevel(1),
                Stamps = new List<UserStampInfo>()
            };
        }

        var checkpointIds = profile.Stamps.Select(s => s.CheckpointId).ToList();
        var checkpointNames = await _checkpoints.GetNamesByIdsAsync(checkpointIds, ct);

        var stamps = profile.Stamps
            .Select(s => new UserStampInfo
            {
                CheckpointId = s.CheckpointId,
                CheckpointName = checkpointNames.GetValueOrDefault(s.CheckpointId),
                UnlockedAt = s.UnlockedAt
            })
            .ToList();

        return new GamificationStatus
        {
            TotalXp = profile.TotalXp,
            CurrentLevel = profile.CurrentLevel,
            CheckinsCount = profile.CheckinsCount,
            StampsUnlocked = profile.StampsUnlocked,
            BadgesEarned = profile.BadgesEarned,
            NextLevelXp = UserGamificationProfile.CalculateXpForLevel(profile.CurrentLevel + 1),
            Stamps = stamps
        };
    }

    // ── Private helpers ────────────────────────────────────────────────────────

    private async Task<UserGamificationProfile> GetOrCreateProfileAsync(
        Guid userId, CancellationToken ct)
    {
        var profile = await _profiles.GetByUserIdAsync(userId, ct);

        if (profile != null) return profile;

        profile = UserGamificationProfile.Create(userId);
        _profiles.Add(profile);
        // Không save ở đây — caller quyết định ranh giới transaction.
        return profile;
    }
}
