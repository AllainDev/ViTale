using Application.Interfaces.Repositories;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Domain.Tests.Persistence;

/// <summary>
/// TASK-14b: kiểm tra luồng lưu gamification qua EF Core THẬT (InMemory),
/// mỗi "request" dùng một DbContext riêng như scope DI trong WebApi.
/// Bắt các lỗi mà unit test với repository giả không thấy được:
///   F-024 — hai profile cho cùng user trong một request,
///   F-025 — con mới (stamp/xp) có sẵn Id bị EF coi là bản ghi cũ,
///   F-026 — user_stamps/xp_transactions.user_id phải là traveler id.
/// </summary>
public class GamificationPersistenceTests
{
    private readonly string _dbName = $"GamificationDb_{Guid.NewGuid()}";

    private ApplicationDbContext NewContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(_dbName)
            .Options);

    private sealed class NoNamesCheckpointRepo : ICheckpointRepository
    {
        public Task<Checkpoint?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<Checkpoint?>(null);
        public Task<IReadOnlyList<Checkpoint>> GetAllActiveAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Checkpoint>>(Array.Empty<Checkpoint>());
        public Task<IReadOnlyList<Checkpoint>> GetActiveAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Checkpoint>>(Array.Empty<Checkpoint>());
        public Task<IReadOnlyList<(Checkpoint Checkpoint, double DistanceMeters)>> GetNearbyAsync(decimal lat, decimal lng, int radiusMeters, int maxResults = 20, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<(Checkpoint, double)>>(Array.Empty<(Checkpoint, double)>());
        public Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());
        public Task<IReadOnlyList<Checkpoint>> GetPublishedWithDetailsAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Checkpoint>>(new List<Checkpoint>());
    }

    /// <summary>Mô phỏng các bước 6–8 của CheckinService trong MỘT request.</summary>
    private async Task CheckinAsync(Guid traveler, Guid checkpoint)
    {
        await using var db = NewContext();
        var repo = new GamificationProfileRepository(db);
        var service = new GamificationService(repo, new NoNamesCheckpointRepo());

        await service.AwardXpAsync(traveler, 50, XpSource.Checkin);
        await service.UnlockDigitalStampAsync(traveler, checkpoint);
        var profile = await repo.GetByUserIdAsync(traveler);
        profile!.IncrementCheckins();

        await repo.SaveChangesAsync();
    }

    [Fact]
    public async Task FirstCheckin_NewUser_PersistsOneProfileWithStampAndXp()
    {
        var traveler = Guid.NewGuid();
        var checkpoint = Guid.NewGuid();

        await CheckinAsync(traveler, checkpoint);

        await using var db = NewContext();
        var profiles = await db.UserGamificationProfiles.Where(p => p.UserId == traveler).ToListAsync();
        Assert.Single(profiles);
        Assert.Equal(50, profiles[0].TotalXp);
        Assert.Equal(1, profiles[0].CheckinsCount);
        Assert.Equal(1, profiles[0].StampsUnlocked);

        var stamp = Assert.Single(await db.UserStamps.ToListAsync());
        Assert.Equal(traveler, stamp.UserId);
        Assert.Equal(checkpoint, stamp.CheckpointId);

        var xp = Assert.Single(await db.XpTransactions.ToListAsync());
        Assert.Equal(traveler, xp.UserId);
        Assert.Equal(50, xp.Amount);
    }

    [Fact]
    public async Task SecondCheckpoint_ExistingUser_AddsStampAndXp()
    {
        var traveler = Guid.NewGuid();
        await CheckinAsync(traveler, Guid.NewGuid());
        await CheckinAsync(traveler, Guid.NewGuid());

        await using var db = NewContext();
        var profile = Assert.Single(await db.UserGamificationProfiles.Where(p => p.UserId == traveler).ToListAsync());
        Assert.Equal(100, profile.TotalXp);
        Assert.Equal(2, profile.CheckinsCount);
        Assert.Equal(2, profile.StampsUnlocked);
        Assert.Equal(2, await db.UserStamps.CountAsync(s => s.UserId == traveler));
        Assert.Equal(2, await db.XpTransactions.CountAsync(t => t.UserId == traveler));
    }

    [Fact]
    public async Task StampQueries_ByTravelerId_FindPersistedStamp()
    {
        var traveler = Guid.NewGuid();
        var checkpoint = Guid.NewGuid();
        await CheckinAsync(traveler, checkpoint);

        await using var db = NewContext();
        var repo = new GamificationProfileRepository(db);
        Assert.NotNull(await repo.GetStampAsync(traveler, checkpoint));
    }

    [Fact]
    public async Task GetStampAsync_FindsStampAddedEarlierInSameRequest()
    {
        var traveler = Guid.NewGuid();
        var checkpoint = Guid.NewGuid();

        await using var db = NewContext();
        var repo = new GamificationProfileRepository(db);
        var service = new GamificationService(repo, new NoNamesCheckpointRepo());
        await service.UnlockDigitalStampAsync(traveler, checkpoint);

        Assert.NotNull(await repo.GetStampAsync(traveler, checkpoint));
    }
}
