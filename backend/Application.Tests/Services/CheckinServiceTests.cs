using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;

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
        public Task<IReadOnlyList<Checkpoint>> GetPublishedWithDetailsAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Checkpoint>>(new List<Checkpoint>());
    }

    private sealed class FakeCheckinRecords : ICheckinRecordRepository
    {
        public readonly List<CheckinRecord> Added = new();
        public CheckinRecord? LastGps;
        public void Add(CheckinRecord record) => Added.Add(record);
        public Task<bool> ExistsAsync(Guid t, Guid c, Guid g, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CheckinRecord> CreateAsync(CheckinRecord r, CancellationToken ct = default) => throw new NotSupportedException("CheckinService phải dùng Add, không CreateAsync");
        public Task<IReadOnlyList<CheckinRecord>> GetByTravelerIdAsync(Guid t, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> GetVisitedCheckpointIdsAsync(Guid t, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CheckinRecord?> GetLastGpsCheckinAsync(Guid t, CancellationToken ct = default) => Task.FromResult(LastGps);
    }

    private sealed class FakeDollTokens : IDollTokenRepository
    {
        public string? OwnedRegion;
        public Task<bool> OwnsDollInRegionAsync(Guid u, Guid? regionId, string region, CancellationToken ct = default) => Task.FromResult(OwnedRegion == region);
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

    /// <summary>Haversine thật, dùng cho test V18 cần khoảng cách chính xác.</summary>
    private sealed class RealGeo : IGeolocationService
    {
        public double CalculateDistanceMeters(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
        {
            const double R = 6_371_000;
            var dLat = Deg2rad((double)lat2 - (double)lat1);
            var dLon = Deg2rad((double)lon2 - (double)lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                  + Math.Cos(Deg2rad((double)lat1)) * Math.Cos(Deg2rad((double)lat2))
                  * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return 2 * R * Math.Asin(Math.Min(1, Math.Sqrt(a)));
        }
        public bool IsWithinRadius(decimal lat, decimal lon, decimal cLat, decimal cLon, int r)
            => CalculateDistanceMeters(lat, lon, cLat, cLon) <= r;
        private static double Deg2rad(double d) => d * Math.PI / 180;
    }

    /// <summary>Dịch điểm theo mét về phía bắc (khớp Haversine).</summary>
    private static decimal OffsetNorth(decimal lat, double meters)
        => lat + (decimal)(meters / 111_194.93);

    private sealed class FakeTokens : ITokenService
    {
        public Application.Interfaces.Services.TokenValidationResult Result = new() { IsValid = false, ErrorMessage = "bad token" };
        public string? Region = "Hà Nội";
        public Task<Application.Interfaces.Services.TokenValidationResult> ValidateTokenAsync(string token, Guid userId, CancellationToken ct = default) => Task.FromResult(Result);
        public Task<string?> GetDollRegionPublicAsync(Guid dollId, CancellationToken ct = default) => Task.FromResult(Region);
        public Task<IReadOnlyList<DollToken>> GenerateTokensAsync(Guid productId, int count, string? batchLabel, Guid? staffId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Application.Interfaces.Services.TokenInventory> GetUserTokenInventoryAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Application.Interfaces.Services.TokenValidationResult> ValidateTokenForRegionAsync(string token, Guid userId, string? r, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> RevokeTokenAsync(string token, Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public bool HasValidSignature(string token) => throw new NotSupportedException();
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
        new(_profiles, _checkpoints, _records, _dolls, _gamification, new FakeGeo(), _tokens, NullLogger<CheckinService>.Instance);

    private Task<GamificationCheckinResult> CheckinHere() =>
        Sut().ProcessGamificationCheckinAsync(_user, Lat, Lng, 10, null);

    // ── Tests ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Checkin_Rejects_LatitudeOutOfRange()
    {
        var r = await Sut().ProcessGamificationCheckinAsync(_user, 91m, Lng, null);
        r.Success.Should().BeFalse();
        r.ErrorCode.Should().Be("INVALID_COORDS");
    }

    [Fact]
    public async Task Checkin_Rejects_LongitudeOutOfRange()
    {
        var r = await Sut().ProcessGamificationCheckinAsync(_user, Lat, -181m, null);
        r.ErrorCode.Should().Be("INVALID_COORDS");
    }

    [Fact]
    public async Task Checkin_Rejects_WhenNoCheckpointInRange()
    {
        var r = await Sut().ProcessGamificationCheckinAsync(_user, 10.7769m, 106.7009m, 10);
        r.ErrorCode.Should().Be("OUT_OF_RANGE");
        // V18: details mang số liệu (khoảng cách + bán kính); chuỗi thông báo
        // do frontend dịch qua userMessage(err) theo ErrorCode.
        r.ErrorDetails.Should().NotBeNull();
        r.ErrorDetails!["distanceMeters"].Should().Be(5000.0);
        r.ErrorDetails["radiusMeters"].Should().Be(100.0);
        _records.Added.Should().BeEmpty();
    }

    [Fact]
    public async Task Checkin_Awards50Xp_OnFirstVisit()
    {
        var r = await CheckinHere();

        r.Success.Should().BeTrue();
        r.XpAwarded.Should().Be(50);
        r.IsNewStamp.Should().BeTrue();
        r.HasDollBonus.Should().BeFalse();
        _records.Added.Should().ContainSingle();          // CheckinRecord được Add…
        _profiles.SaveCount.Should().Be(1, "cả check-in phải ghi trong ĐÚNG MỘT lần save (một transaction)");
    }

    [Fact]
    public async Task Checkin_Awards150Xp_OnFirstVisitWithDoll()
    {
        _dolls.OwnedRegion = "Hà Nội";

        var r = await CheckinHere();

        r.XpAwarded.Should().Be(150, "lần đầu 50 XP + thưởng doll cùng vùng 100 XP");
        r.HasDollBonus.Should().BeTrue();
        r.DollRegion.Should().Be("Hà Nội");
        _gamification.StampDollBonus.Should().BeTrue();
    }

    [Fact]
    public async Task Checkin_Rejects_WhenAlreadyFullyRewarded()
    {
        _profiles.Stamps.Add(UserStamp.Create(_user, _cp.Id, hasDollBonus: true));

        var r = await CheckinHere();

        r.ErrorCode.Should().Be("ALREADY_COMPLETED");
        _profiles.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Checkin_Rejects_WhenRevisitWithoutNewDoll()
    {
        _profiles.Stamps.Add(UserStamp.Create(_user, _cp.Id, hasDollBonus: false));

        var r = await CheckinHere();

        r.ErrorCode.Should().Be("NO_XP_AVAILABLE");
        _gamification.AwardedXp.Should().Be(0);
    }

    [Fact]
    public async Task Checkin_ReturnsAlreadyCompleted_OnConflictException()
    {
        _profiles.ThrowOnSave = new ConflictException("dup");

        var r = await CheckinHere();

        r.Success.Should().BeFalse();
        r.ErrorCode.Should().Be("ALREADY_COMPLETED");
    }

    // ── V18: GPS hardening ────────────────────────────────────────────────

    private CheckinService SutRealGeo() =>
        new(_profiles, _checkpoints, _records, _dolls, _gamification, new RealGeo(), _tokens, NullLogger<CheckinService>.Instance);

    [Fact]
    public async Task HugeAccuracy_IsRejected_NotAccepted()
    {
        var userAt = OffsetNorth(Lat, 900); // ~900 m về phía bắc
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, userAt, Lng, 100000);
        r.ErrorCode.Should().Be("GPS_INACCURATE");
        r.ErrorDetails!["accuracyMeters"].Should().Be(100000.0);
    }

    [Fact]
    public async Task NullAccuracy_Invalid()
    {
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, Lat, Lng, null);
        r.ErrorCode.Should().Be("INVALID_COORDS");
    }

    [Fact]
    public async Task NegativeAccuracy_Invalid()
    {
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, Lat, Lng, -5);
        r.ErrorCode.Should().Be("INVALID_COORDS");
    }

    [Fact]
    public async Task ZeroZero_Invalid()
    {
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, 0m, 0m, 10);
        r.ErrorCode.Should().Be("INVALID_COORDS");
    }

    [Fact]
    public async Task WithinRadiusPlusBuffer_Succeeds()
    {
        var userAt = OffsetNorth(Lat, 139);
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, userAt, Lng, 40);
        r.Success.Should().BeTrue();
        r.CheckpointId.Should().Be(_cp.Id);
    }

    [Fact]
    public async Task JustOutside_OutOfRange_WithDetails()
    {
        var userAt = OffsetNorth(Lat, 141);
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, userAt, Lng, 40);
        r.ErrorCode.Should().Be("OUT_OF_RANGE");
        var dist = (double)r.ErrorDetails!["distanceMeters"];
        dist.Should().BeInRange(140.0, 142.0);
        r.ErrorDetails["radiusMeters"].Should().Be(100.0);
    }

    [Fact]
    public async Task BufferIsCapped()
    {
        // accuracy 120 ⇒ đệm = min(120, 50) = 50 ⇒ 155 m > 100+50 ⇒ ngoài.
        var userAt = OffsetNorth(Lat, 155);
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, userAt, Lng, 120);
        r.ErrorCode.Should().Be("OUT_OF_RANGE");
    }

    [Fact]
    public async Task OnBoundary_Succeeds()
    {
        // 149.5 m + đệm 50 = 199.5; cp.Radius 100; 199.5 > 100 ⇒ ngoài.
        // Thực ra 100 + 50 = 150; 149.5 ≤ 150 ⇒ TRONG.
        var userAt = OffsetNorth(Lat, 149.5);
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, userAt, Lng, 50);
        r.Success.Should().BeTrue();
    }

    [Fact]
    public async Task ChosenCheckpoint_IsUsed()
    {
        // Checkpoint xa hơn (300 m về bắc) vẫn trong bán kính + đệm 200 m.
        var cpFar = Checkpoint.Create("Xa hơn", OffsetNorth(Lat, 300), Lng, 100, "Hà Nội");
        _checkpoints.All.Add(cpFar);

        // Checkpoint gần (150 m) nhưng đã thăm + có doll bonus rồi.
        var visited = Checkpoint.Create("Đã thăm", OffsetNorth(Lat, 150), Lng, 100, "Hà Nội");
        _checkpoints.All.Add(visited);
        _profiles.Stamps.Add(UserStamp.Create(_user, visited.Id, hasDollBonus: true));

        var userAt = OffsetNorth(Lat, 250); // gần cpFar hơn visited
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, userAt, Lng, 10, cpFar.Id);

        r.Success.Should().BeTrue();
        r.CheckpointId.Should().Be(cpFar.Id);
    }

    [Fact]
    public async Task NearestWins_WhenNoneChosen()
    {
        // 2 điểm cùng vùng bán kính, điểm gần hơn phải thắng.
        var cpNear = Checkpoint.Create("Gần", OffsetNorth(Lat, 30), Lng, 100, "Hà Nội");
        var cpFar = Checkpoint.Create("Xa", OffsetNorth(Lat, 120), Lng, 100, "Hà Nội");
        _checkpoints.All.Add(cpNear);
        _checkpoints.All.Add(cpFar);
        // Lưu ý: _cp (Lat,Lng) cũng nằm trong danh sách, với bán kính 100.
        // Khi user ở đúng (Lat,Lng), _cp sẽ thắng vì khoảng cách = 0.
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, OffsetNorth(Lat, 50), Lng, 10);
        r.Success.Should().BeTrue();
        // _cp ở (Lat,Lng) cách 50 m; cpNear ở Lat+30 cách 20 m ⇒ cpNear thắng.
        r.CheckpointId.Should().Be(cpNear.Id);
    }

    [Fact]
    public async Task TeleportFar_Rejected()
    {
        // Lần trước 100 km về bắc, 600 s trước ⇒ 100 km / 600 s ≈ 167 m/s > 83 m/s.
        _records.LastGps = CheckinRecord.CreateGamificationCheckin(
            _user, _cp.Id,
            latitude: (double)OffsetNorth(Lat, 100_000),
            longitude: (double)Lng,
            accuracy: 10, xpAwarded: 0, dollTokenId: null);
        // ép thời điểm về 600 s trước: checkin record mặc định DateTime.UtcNow.
        typeof(CheckinRecord).GetProperty("CheckinAt")!
            .SetValue(_records.LastGps, DateTime.UtcNow.AddSeconds(-600));

        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, Lat, Lng, 10);
        r.ErrorCode.Should().Be("MOVING_TOO_FAST");
    }

    [Fact]
    public async Task ShortJitter_Allowed()
    {
        // Lần trước cách 500 m, 1 s trước ⇒ dưới 1 km không xét tốc độ.
        _records.LastGps = CheckinRecord.CreateGamificationCheckin(
            _user, _cp.Id,
            latitude: (double)OffsetNorth(Lat, 500),
            longitude: (double)Lng,
            accuracy: 10, xpAwarded: 0, dollTokenId: null);
        typeof(CheckinRecord).GetProperty("CheckinAt")!
            .SetValue(_records.LastGps, DateTime.UtcNow.AddSeconds(-1));

        var userAt = OffsetNorth(Lat, 50);
        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, userAt, Lng, 10);
        r.Success.Should().BeTrue();
    }

    [Fact]
    public async Task NormalTravel_Allowed()
    {
        // 30 phút đi được 5 km ⇒ 5 km / 1800 s ≈ 2.8 m/s ≪ 83 m/s.
        _records.LastGps = CheckinRecord.CreateGamificationCheckin(
            _user, _cp.Id,
            latitude: (double)OffsetNorth(Lat, 5_000),
            longitude: (double)Lng,
            accuracy: 10, xpAwarded: 0, dollTokenId: null);
        typeof(CheckinRecord).GetProperty("CheckinAt")!
            .SetValue(_records.LastGps, DateTime.UtcNow.AddMinutes(-30));

        var r = await SutRealGeo().ProcessGamificationCheckinAsync(_user, Lat, Lng, 10);
        r.Success.Should().BeTrue();
    }
}
