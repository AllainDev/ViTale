using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.ValueObjects;

namespace Application.Tests.Services;

/// <summary>
/// TASK-14 bước 6.2 — CheckinService chạy hoàn toàn trên fake port, KHÔNG cần Postgres.
/// </summary>
public class CheckinServiceTests
{
    private const decimal Lat = 21.0285m;
    private const decimal Lng = 105.8542m;

    // ── Fakes ────────────────────────────────────────────────────────────────

    private sealed class FakeProfiles : IGamificationProfileRepository
    {
        public UserGamificationProfile? Profile;
        public readonly List<UserStamp> Stamps = new();
        public List<UserStamp> StampsInRegion = new();
        public Exception? ThrowOnSave;
        public int SaveCount;

        public Task<UserGamificationProfile?> GetByUserIdAsync(Guid u, CancellationToken ct = default) => Task.FromResult(Profile);
        public Task<UserGamificationProfile?> GetByUserIdWithStampsAsync(Guid u, CancellationToken ct = default) => Task.FromResult(Profile);
        public Task<UserGamificationProfile?> GetByUserIdWithStampsReadOnlyAsync(Guid u, CancellationToken ct = default) => Task.FromResult(Profile);
        public void Add(UserGamificationProfile p) => Profile = p;
        public Task<UserStamp?> GetStampAsync(Guid u, Guid c, CancellationToken ct = default)
            => Task.FromResult(Stamps.FirstOrDefault(s => s.UserId == u && s.CheckpointId == c));
        public Task<IReadOnlyList<UserStamp>> GetStampsInRegionAsync(Guid u, string region, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<UserStamp>>(StampsInRegion);
        public Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            SaveCount++;
            if (ThrowOnSave is not null) throw ThrowOnSave;
            return Task.FromResult(1);
        }
    }

    private sealed class FakeCheckpoints : ICheckpointRepository
    {
        public List<Checkpoint> All = new();
        public Task<Checkpoint?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(All.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Checkpoint>> GetAllActiveAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Checkpoint>>(All.Where(c => c.IsActive).ToList());
        public Task<IReadOnlyList<Checkpoint>> GetActiveAsync(CancellationToken ct = default) => GetAllActiveAsync(ct);
        public Task<IReadOnlyList<(Checkpoint Checkpoint, double DistanceMeters)>> GetNearbyAsync(decimal lat, decimal lng, int radiusMeters, int maxResults = 20, CancellationToken ct = default)
            => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(All.Where(c => ids.Contains(c.Id)).ToDictionary(c => c.Id, c => c.Name));
    }

    private sealed class FakeCheckinRecords : ICheckinRecordRepository
    {
        public readonly List<CheckinRecord> Added = new();
        public void Add(CheckinRecord record) => Added.Add(record);
        public Task<bool> ExistsAsync(Guid t, Guid c, Guid g, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CheckinRecord> CreateAsync(CheckinRecord r, CancellationToken ct = default) => throw new NotSupportedException("CheckinService phải dùng Add, không CreateAsync");
        public Task<IReadOnlyList<CheckinRecord>> GetByTravelerIdAsync(Guid t, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> GetVisitedCheckpointIdsAsync(Guid t, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeDollTokens : IDollTokenRepository
    {
        public string? OwnedRegion;
        public Task<bool> OwnsDollInRegionAsync(Guid u, string region, CancellationToken ct = default) => Task.FromResult(OwnedRegion == region);
    }

    private sealed class FakeGamification : IGamificationService
    {
        public int AwardedXp;
        public bool? StampDollBonus;
        public int DollBonusToReturn = 100;
        public Task<XpAwardResult> AwardXpAsync(Guid u, int xp, XpSource s, CancellationToken ct = default)
        {
            AwardedXp += xp;
            return Task.FromResult(new XpAwardResult { PreviousXp = 0, NewXp = AwardedXp, PreviousLevel = 0, NewLevel = 0 });
        }
        public Task<StampUnlockResult> UnlockDigitalStampAsync(Guid u, Guid c, bool hasDollBonus = false, CancellationToken ct = default)
        {
            StampDollBonus = hasDollBonus;
            return Task.FromResult(new StampUnlockResult { IsNew = true, CheckpointId = c });
        }
        public Task<int> AwardDollBonusXpAsync(Guid u, Guid c, CancellationToken ct = default) => Task.FromResult(DollBonusToReturn);
        public Task<LevelUpResult> CheckAndProcessLevelUpAsync(Guid u, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<GamificationStatus> GetUserGamificationStatusAsync(Guid u, CancellationToken ct = default) => throw new NotSupportedException();
    }

    /// <summary>Khoảng cách giả: đúng toạ độ checkpoint = 0 m, còn lại 5000 m.</summary>
    private sealed class FakeGeo : IGeolocationService
    {
        public double CalculateDistanceMeters(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
            => lat1 == lat2 && lon1 == lon2 ? 0 : 5000;
        public bool IsWithinRadius(decimal lat, decimal lon, decimal cLat, decimal cLon, int r)
            => CalculateDistanceMeters(lat, lon, cLat, cLon) <= r;
    }

    private sealed class FakeTokens : ITokenService
    {
        public Application.Interfaces.Services.TokenValidationResult Result = new() { IsValid = false, ErrorMessage = "bad token" };
        public string? Region = "Hà Nội";
        public Task<Application.Interfaces.Services.TokenValidationResult> ValidateTokenAsync(string token, Guid userId, CancellationToken ct = default) => Task.FromResult(Result);
        public Task<string?> GetDollRegionPublicAsync(Guid dollId, CancellationToken ct = default) => Task.FromResult(Region);
        public Task<Application.Interfaces.Services.TokenGenerationResult> GenerateTokenForDollAsync(Guid dollId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Application.Interfaces.Services.TokenInventory> GetUserTokenInventoryAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Application.Interfaces.Services.TokenValidationResult> ValidateTokenForRegionAsync(string token, Guid userId, string? r, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> RevokeTokenAsync(string token, Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    private readonly FakeProfiles _profiles = new();
    private readonly FakeCheckpoints _checkpoints = new();
    private readonly FakeCheckinRecords _records = new();
    private readonly FakeDollTokens _dolls = new();
    private readonly FakeGamification _gamification = new();
    private readonly FakeTokens _tokens = new();
    private readonly Guid _user = Guid.NewGuid();
    private readonly Checkpoint _cp;

    public CheckinServiceTests()
    {
        _cp = Checkpoint.Create("Hồ Gươm", Lat, Lng, 100, "Hà Nội");
        _checkpoints.All.Add(_cp);
    }

    private CheckinService Sut() =>
        new(_profiles, _checkpoints, _records, _dolls, _gamification, new FakeGeo(), _tokens);

    private Task<GamificationCheckinResult> CheckinHere() =>
        Sut().ProcessGamificationCheckinAsync(_user, Lat, Lng, 10, null);

    // ── Tests ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Checkin_Rejects_LatitudeOutOfRange()
    {
        var r = await Sut().ProcessGamificationCheckinAsync(_user, 91m, Lng, null);
        Assert.False(r.Success);
        Assert.Equal("INVALID_COORDS", r.ErrorCode);
    }

    [Fact]
    public async Task Checkin_Rejects_LongitudeOutOfRange()
    {
        var r = await Sut().ProcessGamificationCheckinAsync(_user, Lat, -181m, null);
        Assert.Equal("INVALID_COORDS", r.ErrorCode);
    }

    [Fact]
    public async Task Checkin_Rejects_WhenNoCheckpointInRange()
    {
        var r = await Sut().ProcessGamificationCheckinAsync(_user, 10.7769m, 106.7009m, 10);
        Assert.Equal("OUT_OF_RANGE", r.ErrorCode);
        Assert.Contains("5000m", r.ErrorMessage);
        Assert.Contains("Hồ Gươm", r.ErrorMessage);
        Assert.Empty(_records.Added);
    }

    [Fact]
    public async Task Checkin_Awards50Xp_OnFirstVisit()
    {
        var r = await CheckinHere();

        Assert.True(r.Success);
        Assert.Equal(50, r.XpAwarded);
        Assert.True(r.IsNewStamp);
        Assert.False(r.HasDollBonus);
        Assert.Single(_records.Added);          // CheckinRecord được Add…
        Assert.Equal(1, _profiles.SaveCount);   // …và ghi bằng ĐÚNG MỘT lần save
    }

    [Fact]
    public async Task Checkin_Awards150Xp_OnFirstVisitWithDoll()
    {
        _dolls.OwnedRegion = "Hà Nội";

        var r = await CheckinHere();

        Assert.Equal(150, r.XpAwarded);
        Assert.True(r.HasDollBonus);
        Assert.Equal("Hà Nội", r.DollRegion);
        Assert.True(_gamification.StampDollBonus);
    }

    [Fact]
    public async Task Checkin_Rejects_WhenAlreadyFullyRewarded()
    {
        _profiles.Stamps.Add(UserStamp.Create(_user, _cp.Id, hasDollBonus: true));

        var r = await CheckinHere();

        Assert.Equal("ALREADY_COMPLETED", r.ErrorCode);
        Assert.Equal(0, _profiles.SaveCount);
    }

    [Fact]
    public async Task Checkin_Rejects_WhenRevisitWithoutNewDoll()
    {
        _profiles.Stamps.Add(UserStamp.Create(_user, _cp.Id, hasDollBonus: false));

        var r = await CheckinHere();

        Assert.Equal("NO_XP_AVAILABLE", r.ErrorCode);
        Assert.Equal(0, _gamification.AwardedXp);
    }

    [Fact]
    public async Task Checkin_ReturnsAlreadyCompleted_OnConflictException()
    {
        _profiles.ThrowOnSave = new ConflictException("dup");

        var r = await CheckinHere();

        Assert.False(r.Success);
        Assert.Equal("ALREADY_COMPLETED", r.ErrorCode);
    }

    [Fact]
    public async Task ClaimDoll_ReturnsInvalidToken_WhenTokenServiceFails()
    {
        var r = await Sut().ClaimDollAsync(_user, "not-a-token");

        Assert.False(r.Success);
        Assert.Equal("INVALID_TOKEN", r.ErrorCode);
    }

    [Fact]
    public async Task ClaimDoll_AwardsRetroactiveBonus_WhenStampWithoutBonusExists()
    {
        _tokens.Result = new() { IsValid = true, DollId = Guid.NewGuid(), DollName = "Búp bê Hà Nội" };
        _profiles.StampsInRegion = new() { UserStamp.Create(_user, _cp.Id, hasDollBonus: false) };

        var r = await Sut().ClaimDollAsync(_user, "valid-token");

        Assert.True(r.Success);
        Assert.True(r.RetroactiveBonusAwarded);
        Assert.Equal(100, r.XpAwarded);
        Assert.Equal("Hà Nội", r.Region);
    }
}
