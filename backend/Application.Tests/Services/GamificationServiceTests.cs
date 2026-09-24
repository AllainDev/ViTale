using Application.Interfaces.Repositories;
using Application.Services;
using Domain.Entities;
using Domain.Enums;

namespace Application.Tests.Services;

public class GamificationServiceTests
{
    // ── Fake port: in-memory, không cần EF ──────────────────────────────
    private sealed class FakeProfileRepo : IGamificationProfileRepository
    {
        public UserGamificationProfile? Profile;
        public readonly List<UserStamp> Stamps = new();
        public int SaveCount;

        public Task<UserGamificationProfile?> GetByUserIdAsync(Guid u, CancellationToken ct = default)
            => Task.FromResult(Profile);
        public Task<UserGamificationProfile?> GetByUserIdWithStampsAsync(Guid u, CancellationToken ct = default)
            => Task.FromResult(Profile);
        public Task<UserGamificationProfile?> GetByUserIdWithStampsReadOnlyAsync(Guid u, CancellationToken ct = default)
            => Task.FromResult(Profile);
        public void Add(UserGamificationProfile p) => Profile = p;
        public Task<UserStamp?> GetStampAsync(Guid u, Guid c, CancellationToken ct = default)
            => Task.FromResult(Stamps.FirstOrDefault(s => s.UserId == u && s.CheckpointId == c));
        public Task<IReadOnlyList<UserStamp>> GetStampsInRegionAsync(Guid u, string region, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<UserStamp>>(Array.Empty<UserStamp>());
        public Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            SaveCount++;
            return Task.FromResult(1);
        }
    }

    private sealed class FakeCheckpointRepo : ICheckpointRepository
    {
        public Dictionary<Guid, string> Names = new();

        public Task<Checkpoint?> GetByIdAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<Checkpoint?>(null);
        public Task<IReadOnlyList<Checkpoint>> GetAllActiveAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Checkpoint>>(Array.Empty<Checkpoint>());
        public Task<IReadOnlyList<Checkpoint>> GetActiveAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Checkpoint>>(Array.Empty<Checkpoint>());
        public Task<IReadOnlyList<(Checkpoint Checkpoint, double DistanceMeters)>> GetNearbyAsync(
            decimal lat, decimal lng, int radiusMeters, int maxResults = 20, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<(Checkpoint, double)>>(Array.Empty<(Checkpoint, double)>());
        public Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(
            IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(
                ids.Where(Names.ContainsKey).ToDictionary(i => i, i => Names[i]));
    }

    [Fact]
    public async Task AwardXp_CreatesProfile_AndAccumulates()
    {
        var repo = new FakeProfileRepo();
        var sut = new GamificationService(repo, new FakeCheckpointRepo());
        var user = Guid.NewGuid();

        var result = await sut.AwardXpAsync(user, 50, XpSource.Checkin);

        Assert.Equal(0, result.PreviousXp);
        Assert.Equal(50, result.NewXp);
        Assert.NotNull(repo.Profile);
    }

    [Fact]
    public async Task AwardXp_LevelsUp_At100Xp()
    {
        var repo = new FakeProfileRepo();
        var sut = new GamificationService(repo, new FakeCheckpointRepo());
        var user = Guid.NewGuid();

        await sut.AwardXpAsync(user, 50, XpSource.Checkin);
        var result = await sut.AwardXpAsync(user, 50, XpSource.Checkin);

        // Ngưỡng level 1 = 100 × 1^1.5 = 100
        Assert.Equal(100, result.NewXp);
        Assert.Equal(1, result.NewLevel);
        Assert.Equal(0, result.PreviousLevel);
    }

    [Fact]
    public async Task UnlockStamp_IsIdempotent()
    {
        var repo = new FakeProfileRepo();
        var checkpoints = new FakeCheckpointRepo();
        var cp = Guid.NewGuid();
        checkpoints.Names[cp] = "Hồ Gươm";
        var sut = new GamificationService(repo, checkpoints);
        var user = Guid.NewGuid();

        var first  = await sut.UnlockDigitalStampAsync(user, cp);
        var second = await sut.UnlockDigitalStampAsync(user, cp);

        Assert.True(first.IsNew);
        Assert.False(second.IsNew);
        Assert.Equal("Hồ Gươm", first.CheckpointName);
        Assert.Equal(1, repo.Profile!.StampsUnlocked);
    }

    [Fact]
    public async Task AwardDollBonus_ReturnsZero_WhenNoStamp()
    {
        var repo = new FakeProfileRepo();
        var sut = new GamificationService(repo, new FakeCheckpointRepo());

        var xp = await sut.AwardDollBonusXpAsync(Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(0, xp);
        Assert.Equal(0, repo.SaveCount);
    }

    [Fact]
    public async Task AwardDollBonus_ReturnsZero_WhenAlreadyAwarded()
    {
        var user = Guid.NewGuid();
        var cp = Guid.NewGuid();
        var repo = new FakeProfileRepo();
        repo.Stamps.Add(UserStamp.Create(user, cp, hasDollBonus: true));
        var sut = new GamificationService(repo, new FakeCheckpointRepo());

        Assert.Equal(0, await sut.AwardDollBonusXpAsync(user, cp));
    }

    [Fact]
    public async Task AwardDollBonus_Awards100_AndSavesOnce()
    {
        var user = Guid.NewGuid();
        var cp = Guid.NewGuid();
        var repo = new FakeProfileRepo();
        repo.Stamps.Add(UserStamp.Create(user, cp, hasDollBonus: false));
        var sut = new GamificationService(repo, new FakeCheckpointRepo());

        var xp = await sut.AwardDollBonusXpAsync(user, cp);

        Assert.Equal(100, xp);
        Assert.Equal(1, repo.SaveCount);
        Assert.True(repo.Stamps[0].HasDollBonus);
    }

    [Fact]
    public async Task GetStatus_ReturnsZeroes_ForNewUser()
    {
        var sut = new GamificationService(new FakeProfileRepo(), new FakeCheckpointRepo());

        var status = await sut.GetUserGamificationStatusAsync(Guid.NewGuid());

        Assert.Equal(0, status.TotalXp);
        Assert.Equal(0, status.CurrentLevel);
        Assert.Equal(100, status.NextLevelXp);
        Assert.Empty(status.Stamps);
    }
}
