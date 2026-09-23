# TASK-14 — CheckinService → tầng Application

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Kiến trúc |
| **Phụ thuộc** | TASK-13 |
| **Ước lượng** | 3 giờ |

---

## 1. Vấn đề

`backend/Infrastructure/Services/CheckinService.cs` điều phối toàn bộ luồng nghiệp vụ check-in (validate GPS → tìm checkpoint → tính XP → mở tem → ghi lịch sử) nhưng nằm ở tầng `Infrastructure` và inject `ApplicationDbContext`.

Ngoài ra dòng 164–166 bắt lỗi bằng cách **so khớp chuỗi trong message của `DbUpdateException`**:
```csharp
catch (DbUpdateException ex)
    when (ex.InnerException?.Message.Contains("duplicate", ...) == true
       || ex.InnerException?.Message.Contains("unique", ...) == true)
```
Cách này phụ thuộc vào ngôn ngữ và phiên bản của Postgres/Npgsql — đổi locale server là vỡ.

---

## 2. File bị ảnh hưởng

| File | Loại |
|---|---|
| `backend/Application/Interfaces/Repositories/IDollTokenRepository.cs` | **TẠO MỚI** |
| `backend/Application/Interfaces/Repositories/IGamificationProfileRepository.cs` | Thêm 1 method |
| `backend/Application/Interfaces/Repositories/ICheckinRecordRepository.cs` | Thêm 1 method |
| `backend/Infrastructure/Repositories/DollTokenRepository.cs` | **TẠO MỚI** |
| `backend/Infrastructure/Repositories/GamificationProfileRepository.cs` | Thêm method + dịch lỗi unique |
| `backend/Infrastructure/Repositories/CheckinRecordRepository.cs` | Thêm method |
| `backend/Application/Services/CheckinService.cs` | **TẠO MỚI** (chuyển từ Infrastructure) |
| `backend/Infrastructure/Services/CheckinService.cs` | **XOÁ** |
| `backend/WebApi/Program.cs` | Thêm 1 dòng DI |

---

## 3. Các bước thực hiện

### Bước 3.1 — TẠO `Application/Interfaces/Repositories/IDollTokenRepository.cs`

```csharp
namespace Application.Interfaces.Repositories;

public interface IDollTokenRepository
{
    /// <summary>
    /// True khi user sở hữu ít nhất một DollToken trỏ tới sản phẩm loại Doll
    /// có Region trùng <paramref name="region"/>.
    /// Chỉ tính ProductType.Doll — PassportCover và loại khác bị bỏ qua.
    /// </summary>
    Task<bool> OwnsDollInRegionAsync(Guid userId, string region, CancellationToken ct = default);
}
```

### Bước 3.2 — `IGamificationProfileRepository`: thêm 1 method

Thêm vào interface (trước `SaveChangesAsync`):

```csharp
    /// <summary>
    /// Các tem của user thuộc checkpoint nằm trong <paramref name="region"/>.
    /// Trả về entity CÓ theo dõi thay đổi để caller đánh dấu thưởng doll.
    /// </summary>
    Task<IReadOnlyList<UserStamp>> GetStampsInRegionAsync(
        Guid userId, string region, CancellationToken ct = default);
```

### Bước 3.3 — `ICheckinRecordRepository`: thêm 1 method

Thêm vào interface:

```csharp
    /// <summary>
    /// Đưa bản ghi vào theo dõi nhưng KHÔNG ghi DB ngay.
    /// Dùng khi cần gộp nhiều thay đổi vào một lần SaveChanges duy nhất.
    /// </summary>
    void Add(CheckinRecord record);
```

### Bước 3.4 — `Infrastructure/Repositories/CheckinRecordRepository.cs`: triển khai

Thêm vào class:

```csharp
    public void Add(CheckinRecord record) => _db.CheckinRecords.Add(record);
```

### Bước 3.5 — TẠO `Infrastructure/Repositories/DollTokenRepository.cs`

```csharp
using Application.Interfaces.Repositories;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class DollTokenRepository : IDollTokenRepository
{
    private readonly ApplicationDbContext _db;

    public DollTokenRepository(ApplicationDbContext db) => _db = db;

    public Task<bool> OwnsDollInRegionAsync(Guid userId, string region, CancellationToken ct = default) =>
        _db.DollTokens
            .Where(t => t.UserId == userId)
            .Join(
                _db.Products.Where(p => p.ProductType == ProductType.Doll),
                t => t.DollId,
                p => p.Id,
                (t, p) => p.Region)
            .AnyAsync(r => r == region, ct);
}
```

> Query giữ nguyên 1-1 so với `CheckinService.cs` dòng 108–115.

### Bước 3.6 — `GamificationProfileRepository`: thêm method + dịch lỗi unique

Thêm method mới:

```csharp
    public async Task<IReadOnlyList<UserStamp>> GetStampsInRegionAsync(
        Guid userId, string region, CancellationToken ct = default) =>
        await _db.UserStamps
            .Where(s => s.UserId == userId)
            .Join(_db.Checkpoints, s => s.CheckpointId, c => c.Id, (s, c) => new { Stamp = s, c.Region })
            .Where(x => x.Region == region)
            .Select(x => x.Stamp)
            .ToListAsync(ct);
```

Và **thay** `SaveChangesAsync` để dịch lỗi ràng buộc unique thành exception của Domain:

**BEFORE**:
```csharp
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
```

**AFTER**:
```csharp
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Dịch lỗi hạ tầng thành exception của Domain để tầng Application
            // không phải biết gì về EF Core hay Npgsql.
            throw new Domain.Exceptions.ConflictException(
                "A record with the same unique key already exists.");
        }
    }

    /// <summary>
    /// Nhận diện vi phạm ràng buộc unique bằng SQLSTATE 23505 của PostgreSQL,
    /// thay vì so khớp chuỗi trong message (vốn đổi theo locale và phiên bản).
    /// </summary>
    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is Npgsql.PostgresException { SqlState: "23505" };
```

> Thêm `using Npgsql;` **không cần** vì đã viết tên đầy đủ. Package `Npgsql.EntityFrameworkCore.PostgreSQL` đã kéo theo `Npgsql`.
> SQLSTATE `23505` = `unique_violation`, là mã chuẩn của PostgreSQL, không đổi theo locale.

### Bước 3.7 — TẠO `Application/Services/CheckinService.cs`

```csharp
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

        var ownsDollInRegion = await _dollTokens.OwnsDollInRegionAsync(travelerId, checkpoint.Region, ct);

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
```

### Bước 3.8 — XOÁ file cũ

```powershell
Remove-Item C:\Users\Admin\Desktop\ViTale\backend\Infrastructure\Services\CheckinService.cs
```

### Bước 3.9 — `Program.cs`: đăng ký repository mới

**BEFORE**:
```csharp
    builder.Services.AddScoped<IGamificationProfileRepository, GamificationProfileRepository>();
```
**AFTER**:
```csharp
    builder.Services.AddScoped<IGamificationProfileRepository, GamificationProfileRepository>();
    builder.Services.AddScoped<IDollTokenRepository, DollTokenRepository>();
```

> Dòng `AddScoped<ICheckinService, CheckinService>();` (dòng 116) giữ nguyên.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Quên xoá `Infrastructure/Services/CheckinService.cs` | `CS0104` ambiguous reference | Bước 3.8 |
| Dùng `GetAllActiveAsync` thay `GetActiveAsync` | Hai method khác nhau trong cùng interface — kiểm tra kỹ bản triển khai | Đọc `CheckpointRepository.cs` trước, dùng đúng method trả về checkpoint đang hoạt động |
| Giữ lại `catch (DbUpdateException)` trong Application | Application phụ thuộc EF ⇒ không build được | Bắt `Domain.Exceptions.ConflictException` |
| `_checkinRecords.CreateAsync` thay vì `Add` | Save hai lần ⇒ mất tính nguyên tử, có thể double-XP | Dùng `Add` (Bước 3.3) |
| Quên `_profiles.SaveChangesAsync` ở cuối | CheckinRecord không bao giờ được ghi | Giữ đúng Bước 3.7 |
| Sửa công thức bán kính hiệu dụng | Check-in hợp lệ bị từ chối (đúng lỗi đã fix trước đây) | Chuyển 1-1 |
| Đổi thông điệp lỗi tiếng Việt | Frontend so khớp `errorCode`, nhưng người dùng đọc `errorMessage` | Giữ nguyên cả hai |

### ⚠️ Điều kiện tiên quyết: chung một DbContext scope

`_profiles.SaveChangesAsync()` ghi **cả** thay đổi của `_checkinRecords` vì mọi repository đều nhận cùng một `ApplicationDbContext` (đăng ký `Scoped`). **Không** đổi lifetime của bất kỳ repository nào sang `Transient`, nếu không CheckinRecord sẽ lặng lẽ không được ghi.

### ⚠️ Nợ kỹ thuật còn lại (KHÔNG làm trong TASK này)

`Infrastructure/Services/TokenService.cs` vẫn inject `ApplicationDbContext` trực tiếp. Nó là **adapter** triển khai port `ITokenService` nên về mặt kiến trúc là hợp lệ (khác với `CheckinService` vốn là use-case). Ghi vào `FINDINGS.md` nếu muốn theo dõi, nhưng không refactor ở đây.

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- backend/
git clean -fd backend/Application backend/Infrastructure
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build + kiểm tra tĩnh

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Test-Path Infrastructure\Services\CheckinService.cs
# → False

Select-String -Path Application\Services\CheckinService.cs -Pattern "EntityFrameworkCore|ApplicationDbContext|DbUpdateException|Npgsql"
# → phải RỖNG
```

### 6.2 Unit test không cần DB

Tạo `backend/Application.Tests/Services/CheckinServiceTests.cs` với fake cho 7 port. Tối thiểu phải phủ:

| Test | Kỳ vọng |
|---|---|
| `Checkin_Rejects_LatitudeOutOfRange` | `ErrorCode == "INVALID_COORDS"` |
| `Checkin_Rejects_LongitudeOutOfRange` | `ErrorCode == "INVALID_COORDS"` |
| `Checkin_Rejects_WhenNoCheckpointInRange` | `ErrorCode == "OUT_OF_RANGE"`, message chứa khoảng cách |
| `Checkin_Awards50Xp_OnFirstVisit` | `XpAwarded == 50`, `IsNewStamp == true` |
| `Checkin_Awards150Xp_OnFirstVisitWithDoll` | `XpAwarded == 150`, `HasDollBonus == true` |
| `Checkin_Rejects_WhenAlreadyFullyRewarded` | `ErrorCode == "ALREADY_COMPLETED"` |
| `Checkin_Rejects_WhenRevisitWithoutNewDoll` | `ErrorCode == "NO_XP_AVAILABLE"` |
| `Checkin_ReturnsAlreadyCompleted_OnConflictException` | fake `SaveChangesAsync` ném `ConflictException` → `ErrorCode == "ALREADY_COMPLETED"` |
| `ClaimDoll_ReturnsInvalidToken_WhenTokenServiceFails` | `ErrorCode == "INVALID_TOKEN"` |
| `ClaimDoll_AwardsRetroactiveBonus_WhenStampWithoutBonusExists` | `RetroactiveBonusAwarded == true` |

```powershell
dotnet test Application.Tests/Application.Tests.csproj --filter "FullyQualifiedName~CheckinServiceTests"
# → 0 failed, chạy KHÔNG cần Postgres
```

### 6.3 Regression end-to-end (BẮT BUỘC)

Với DB dev đã seed, gọi bằng tài khoản thật:

```powershell
$api = "http://localhost:5000/api/v1"
curl.exe -c c.txt -X POST "$api/auth/login" -H "Content-Type: application/json" `
  -d '{\"email\":\"dev@vitale.vn\",\"password\":\"DevPass123!\"}'

# Check-in lần đầu tại toạ độ của một checkpoint đã seed
curl.exe -s -b c.txt -X POST "$api/gamification/checkin" -H "Content-Type: application/json" `
  -d '{\"latitude\":21.0285,\"longitude\":105.8542,\"accuracyMeters\":10}'
# KỲ VỌNG: success=true, xpAwarded=50 (hoặc 150 nếu tài khoản có doll cùng vùng), isNewStamp=true

# Check-in lại NGAY tại cùng chỗ
curl.exe -s -b c.txt -X POST "$api/gamification/checkin" -H "Content-Type: application/json" `
  -d '{\"latitude\":21.0285,\"longitude\":105.8542,\"accuracyMeters\":10}'
# KỲ VỌNG: success=false, errorCode = ALREADY_COMPLETED hoặc NO_XP_AVAILABLE

# Toạ độ ngoài vùng
curl.exe -s -b c.txt -X POST "$api/gamification/checkin" -H "Content-Type: application/json" `
  -d '{\"latitude\":10.7769,\"longitude\":106.7009,\"accuracyMeters\":10}'
# KỲ VỌNG: errorCode = OUT_OF_RANGE, message nêu khoảng cách tới checkpoint gần nhất
```

### 6.4 CheckinRecord thực sự được ghi

```powershell
docker exec -it vitale_db psql -U postgres -d vitale_db -c `
  "SELECT checkpoint_id, xp_awarded, checkin_at FROM checkin_records ORDER BY checkin_at DESC LIMIT 5;"
```
KỲ VỌNG: có dòng mới ứng với lần check-in thành công ở 6.3. **Nếu bảng rỗng ⇒ quên `SaveChangesAsync`, TASK chưa xong.**

### 6.5 Chống double-XP khi request đồng thời

```powershell
# Reset tem của tài khoản test rồi bắn 10 request check-in song song
$jobs = 1..10 | ForEach-Object {
  Start-Job -ScriptBlock {
    curl.exe -s -b "C:\Users\Admin\Desktop\ViTale\c.txt" -X POST `
      "http://localhost:5000/api/v1/gamification/checkin" -H "Content-Type: application/json" `
      -d '{\"latitude\":21.0285,\"longitude\":105.8542,\"accuracyMeters\":10}'
  }
}
$jobs | Wait-Job | Receive-Job
$jobs | Remove-Job
```
KỲ VỌNG: **đúng một** response `success=true`, phần còn lại `ALREADY_COMPLETED` / `NO_XP_AVAILABLE`. Kiểm tra `total_xp` trong DB chỉ tăng **một** lần.

### 6.6 Toàn bộ test

```powershell
dotnet test backend.slnx
# → số failed KHÔNG tăng
```

---

## 7. Commit

```
refactor(checkin): move the check-in use case into the application layer

CheckinService orchestrated the whole GPS check-in flow but sat in
Infrastructure and injected ApplicationDbContext, and it detected duplicate
stamps by substring-matching the DbUpdateException message, which breaks on
a different Postgres locale or driver version.

- Add IDollTokenRepository plus GetStampsInRegionAsync and
  ICheckinRecordRepository.Add as outbound ports
- Move the service to Application/Services verbatim; XP rules, radius
  calculation and error codes unchanged
- Translate unique-constraint violations in the EF adapter using SQLSTATE
  23505 and surface them as Domain ConflictException
- Batch the checkin record and profile updates into one SaveChanges

Refs: HIGH-2
```
