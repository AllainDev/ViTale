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
        public Task<IReadOnlyList<Checkpoint>> GetPublishedWithDetailsAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Checkpoint>>(new List<Checkpoint>());
    }

    [Fact]
    public async Task AwardXp_CreatesProfile_AndAccumulates()
    {
        var repo = new FakeProfileRepo();
        var sut = new GamificationService(repo, new FakeCheckpointRepo());
        var user = Guid.NewGuid();

        var result = await sut.AwardXpAsync(user, 50, XpSource.Checkin);

        result.PreviousXp.Should().Be(0);
        result.NewXp.Should().Be(50);
        repo.Profile.Should().NotBeNull();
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
        result.NewXp.Should().Be(100);
        result.NewLevel.Should().Be(1, "ngưỡng level 1 là 100 XP (công thức 100 × L^1.5)");
        result.PreviousLevel.Should().Be(0);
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

        first.IsNew.Should().BeTrue();
        second.IsNew.Should().BeFalse();
        first.CheckpointName.Should().Be("Hồ Gươm");
        repo.Profile!.StampsUnlocked.Should().Be(1);
    }

    [Fact]
    public async Task AwardDollBonus_ReturnsZero_WhenNoStamp()
    {
        var repo = new FakeProfileRepo();
        var sut = new GamificationService(repo, new FakeCheckpointRepo());

        var xp = await sut.AwardDollBonusXpAsync(Guid.NewGuid(), Guid.NewGuid());

        xp.Should().Be(0);
        repo.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task AwardDollBonus_ReturnsZero_WhenAlreadyAwarded()
    {
        var user = Guid.NewGuid();
        var cp = Guid.NewGuid();
        var repo = new FakeProfileRepo();
        repo.Stamps.Add(UserStamp.Create(user, cp, hasDollBonus: true));
        var sut = new GamificationService(repo, new FakeCheckpointRepo());

        (await sut.AwardDollBonusXpAsync(user, cp)).Should().Be(0);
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

        xp.Should().Be(100);
        repo.SaveCount.Should().Be(1);
        repo.Stamps[0].HasDollBonus.Should().BeTrue();
    }

    [Fact]
    public async Task GetStatus_ReturnsZeroes_ForNewUser()
    {
        var sut = new GamificationService(new FakeProfileRepo(), new FakeCheckpointRepo());

        var status = await sut.GetUserGamificationStatusAsync(Guid.NewGuid());

        status.TotalXp.Should().Be(0);
        status.CurrentLevel.Should().Be(0);
        status.NextLevelXp.Should().Be(100);
        status.Stamps.Should().BeEmpty();
    }
}
