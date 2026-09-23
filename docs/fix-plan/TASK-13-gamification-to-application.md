# TASK-13 — GamificationService → tầng Application

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Kiến trúc |
| **Phụ thuộc** | TASK-12 |
| **Ước lượng** | 3 giờ |

> ⚠️ Đây là refactor lớn nhất trong toàn bộ kế hoạch. Đọc hết TASK trước khi gõ dòng code đầu tiên.

---

## 1. Vấn đề

`backend/Infrastructure/Services/GamificationService.cs` chứa **core business logic** (cộng XP, lên cấp, mở tem, thưởng doll hồi tố) nhưng:
- Nằm ở tầng `Infrastructure` (tầng adapter) thay vì `Application` (tầng use-case).
- Inject thẳng `ApplicationDbContext` ⇒ nghiệp vụ phụ thuộc EF Core.
- Không unit-test được nếu không dựng DbContext thật.

Theo skill `hexagonal-architecture` của dự án: *"Outbound port interfaces usually live in the application layer, while infrastructure adapters implement them"* — quy tắc đang bị vi phạm.

### Ràng buộc kỹ thuật quan trọng

`Application.csproj` **không tham chiếu** `Microsoft.EntityFrameworkCore`. Vì vậy:
- ❌ **KHÔNG** thêm package EF vào `Application` (sẽ chỉ đổi chỗ vi phạm, không giải quyết).
- ✅ Thay vào đó: định nghĩa **port** trả về kiểu thuần (`IReadOnlyList<T>`, `T?`, `IReadOnlyDictionary<,>`), adapter ở `Infrastructure` mới dùng EF.

---

## 2. File bị ảnh hưởng

| File | Loại |
|---|---|
| `backend/Application/Interfaces/Repositories/IGamificationProfileRepository.cs` | **TẠO MỚI** |
| `backend/Application/Interfaces/Repositories/ICheckpointRepository.cs` | Thêm 1 method |
| `backend/Infrastructure/Repositories/GamificationProfileRepository.cs` | **TẠO MỚI** |
| `backend/Infrastructure/Repositories/CheckpointRepository.cs` | Triển khai method mới |
| `backend/Application/Services/GamificationService.cs` | **TẠO MỚI** (chuyển từ Infrastructure) |
| `backend/Infrastructure/Services/GamificationService.cs` | **XOÁ** |
| `backend/WebApi/Program.cs` | Thêm 1 dòng DI |

---

## 3. Các bước thực hiện

### Bước 3.1 — TẠO `Application/Interfaces/Repositories/IGamificationProfileRepository.cs`

```csharp
using Domain.Entities;

namespace Application.Interfaces.Repositories;

/// <summary>
/// Outbound port cho phần lưu trữ dữ liệu gamification.
/// Trả về kiểu thuần — tầng Application không biết gì về EF Core.
/// </summary>
public interface IGamificationProfileRepository
{
    /// <summary>Lấy profile (có theo dõi thay đổi) — KHÔNG kèm Stamps.</summary>
    Task<UserGamificationProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Lấy profile (có theo dõi thay đổi) KÈM danh sách Stamps.</summary>
    Task<UserGamificationProfile?> GetByUserIdWithStampsAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Lấy profile CHỈ ĐỌC kèm Stamps — dùng cho màn hình hiển thị.</summary>
    Task<UserGamificationProfile?> GetByUserIdWithStampsReadOnlyAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Đưa profile mới vào theo dõi. Chưa ghi DB cho tới khi gọi SaveChangesAsync.</summary>
    void Add(UserGamificationProfile profile);

    /// <summary>Lấy một tem cụ thể (có theo dõi thay đổi).</summary>
    Task<UserStamp?> GetStampAsync(Guid userId, Guid checkpointId, CancellationToken ct = default);

    /// <summary>Ghi mọi thay đổi đang theo dõi xuống DB.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
```

### Bước 3.2 — `ICheckpointRepository`: thêm port tra tên

Thêm vào cuối interface (trước dấu `}`):

```csharp
    /// <summary>
    /// Tra tên của nhiều checkpoint trong MỘT truy vấn.
    /// Id không tồn tại sẽ không xuất hiện trong dictionary trả về.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
```

### Bước 3.3 — `Infrastructure/Repositories/CheckpointRepository.cs`: triển khai

Thêm method vào cuối class:

```csharp
    public async Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return new Dictionary<Guid, string>();

        return await _db.Checkpoints
            .AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);
    }
```

> Mở file trước và kiểm tra tên field DbContext — nếu không phải `_db`, dùng đúng tên đang có.

### Bước 3.4 — TẠO `Infrastructure/Repositories/GamificationProfileRepository.cs`

```csharp
using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class GamificationProfileRepository : IGamificationProfileRepository
{
    private readonly ApplicationDbContext _db;

    public GamificationProfileRepository(ApplicationDbContext db) => _db = db;

    public Task<UserGamificationProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        _db.UserGamificationProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public Task<UserGamificationProfile?> GetByUserIdWithStampsAsync(Guid userId, CancellationToken ct = default) =>
        _db.UserGamificationProfiles
            .Include(p => p.Stamps)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public Task<UserGamificationProfile?> GetByUserIdWithStampsReadOnlyAsync(Guid userId, CancellationToken ct = default) =>
        _db.UserGamificationProfiles
            .AsNoTracking()
            .Include(p => p.Stamps)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public void Add(UserGamificationProfile profile) => _db.UserGamificationProfiles.Add(profile);

    public Task<UserStamp?> GetStampAsync(Guid userId, Guid checkpointId, CancellationToken ct = default) =>
        _db.UserStamps.FirstOrDefaultAsync(s => s.UserId == userId && s.CheckpointId == checkpointId, ct);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
```

### Bước 3.5 — TẠO `Application/Services/GamificationService.cs`

> Đây là bản chuyển 1-1 của `Infrastructure/Services/GamificationService.cs`, chỉ thay `_db.*` bằng lời gọi port. **Logic nghiệp vụ không đổi một dòng nào.**

```csharp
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
```

### Bước 3.6 — XOÁ file cũ

```powershell
Remove-Item C:\Users\Admin\Desktop\ViTale\backend\Infrastructure\Services\GamificationService.cs
```

### Bước 3.7 — `Program.cs`: đăng ký repository mới

**BEFORE** (dòng 92):
```csharp
    builder.Services.AddScoped<ITranslationRepository, TranslationRepository>();
```
**AFTER**:
```csharp
    builder.Services.AddScoped<ITranslationRepository, TranslationRepository>();
    builder.Services.AddScoped<IGamificationProfileRepository, GamificationProfileRepository>();
```

> Dòng `builder.Services.AddScoped<IGamificationService, GamificationService>();` (dòng 115) **giữ nguyên**. `Program.cs` đã có cả `using Infrastructure.Services;` lẫn `using Application.Services;`; sau khi xoá file cũ, tên `GamificationService` chỉ còn một nghĩa duy nhất.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Thêm package EF vào `Application.csproj` | Chỉ đổi chỗ vi phạm, không giải quyết | Chỉ dùng port trả kiểu thuần |
| Quên xoá file cũ ở Infrastructure | `CS0104: 'GamificationService' is an ambiguous reference` | Bước 3.6 |
| `GetByUserIdWithStampsReadOnlyAsync` dùng ở nơi cần ghi | Thay đổi bị âm thầm mất | Chỉ dùng cho `GetUserGamificationStatusAsync` |
| `GetOrCreateProfileAsync` tự `SaveChangesAsync` | Phá ranh giới transaction của `CheckinService` | Giữ nguyên comment + hành vi |
| Sửa công thức XP / level "cho gọn" | Đổi cân bằng game | Chuyển 1-1, không sửa logic |
| Đổi `AwardXpAsync` để tự save | Gọi từ `CheckinService` sẽ save hai lần | Giữ nguyên: không save |

### ⚠️ Điểm tinh tế về EF change-tracking

`GetByUserIdWithStampsAsync` và `GetByUserIdAsync` phải trả về entity **trong cùng một DbContext scope** (Scoped DI) thì `profile.Stamps.Add(stamp)` mới được EF ghi nhận. Cả `IGamificationProfileRepository` lẫn `ApplicationDbContext` đều đăng ký `Scoped` ⇒ điều này được đảm bảo. **Không** đổi lifetime sang `Transient` hay `Singleton`.

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- backend/
git clean -fd backend/Application/Services backend/Infrastructure/Repositories
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build + kiểm tra tĩnh

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Test-Path Infrastructure\Services\GamificationService.cs
# → False

Select-String -Path Application\Services\GamificationService.cs -Pattern "EntityFrameworkCore|ApplicationDbContext|Infrastructure"
# → phải RỖNG

Select-String -Path Application\Application.csproj -Pattern "EntityFrameworkCore"
# → phải RỖNG
```

### 6.2 Unit test không cần DB (BẮT BUỘC tạo — đây là lý do refactor)

Tạo `backend/Application.Tests/Services/GamificationServiceTests.cs`:

```csharp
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
```

```powershell
dotnet test Application.Tests/Application.Tests.csproj --filter "FullyQualifiedName~GamificationServiceTests"
# → Passed! 7 passed, 0 failed
# → Chạy được mà KHÔNG cần Postgres — đây chính là giá trị của refactor
```

### 6.3 Hành vi API không đổi (regression)

Khởi động API và gọi:
```powershell
curl.exe -s -b cookies.txt http://localhost:5000/api/v1/gamification/status
```
So sánh response với bản trước refactor: phải **giống hệt** về cấu trúc và giá trị.

### 6.4 Toàn bộ test

```powershell
dotnet test backend.slnx
# → số failed KHÔNG tăng
```

---

## 7. Commit

```
refactor(gamification): move XP and stamp logic into the application layer

GamificationService lived in Infrastructure and injected ApplicationDbContext
directly, so the core reward rules depended on EF Core and could not be
unit-tested without a real database.

- Add IGamificationProfileRepository and ICheckpointRepository.GetNamesByIdsAsync
  as outbound ports returning plain types (Application has no EF reference)
- Move the service to Application/Services verbatim, swapping _db.* calls for
  port calls; no business rule changed
- Add EF adapters in Infrastructure/Repositories
- Add 7 unit tests that run with in-memory fakes and no database

Refs: HIGH-2
```
