# TASK-05 — Entity RefreshToken + port + adapter + migration

| | |
|---|---|
| **Mức độ** | 🔴 CRITICAL |
| **Nhóm** | Auth |
| **Phụ thuộc** | TASK-04 |
| **Ước lượng** | 2 giờ |

---

## 1. Vấn đề

Hiện tại cookie `vitale_refresh_token` được sinh ra nhưng **server không bao giờ đọc hoặc lưu nó**. Không có nơi nào để:
- đối chiếu refresh token client gửi lên,
- thu hồi (revoke) khi logout / đổi mật khẩu,
- phát hiện token bị dùng lại sau khi đã xoay vòng (token reuse ⇒ dấu hiệu bị trộm).

TASK này chỉ dựng **hạ tầng lưu trữ**. Việc nối vào controller là TASK-06.

---

## 2. File bị ảnh hưởng

| File | Loại |
|---|---|
| `backend/Domain/Entities/RefreshToken.cs` | **TẠO MỚI** |
| `backend/Application/Interfaces/Repositories/IRefreshTokenRepository.cs` | **TẠO MỚI** |
| `backend/Infrastructure/Repositories/RefreshTokenRepository.cs` | **TẠO MỚI** |
| `backend/Infrastructure/Persistence/ApplicationDbContext.cs` | Thêm DbSet + cấu hình |
| `backend/WebApi/Program.cs` | Thêm 1 dòng DI |
| `backend/Infrastructure/Migrations/*_AddRefreshTokens.cs` | Sinh tự động |

---

## 3. Các bước thực hiện

### Bước 3.1 — TẠO `backend/Domain/Entities/RefreshToken.cs`

```csharp
namespace Domain.Entities;

/// <summary>
/// Refresh token lưu trong DB dưới dạng HASH (SHA-256 hex), không bao giờ lưu bản thô.
/// Mỗi lần dùng sẽ bị thu hồi và thay bằng token mới (rotation).
/// Nếu một token ĐÃ bị thu hồi lại được gửi lên → dấu hiệu bị trộm → thu hồi cả chuỗi.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; private set; }

    /// <summary>Traveler sở hữu token này.</summary>
    public Guid TravelerId { get; private set; }

    /// <summary>SHA-256 hex (64 ký tự) của token thô. KHÔNG BAO GIỜ lưu bản thô.</summary>
    public string TokenHash { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    /// <summary>Id của token đã thay thế token này (chuỗi rotation).</summary>
    public Guid? ReplacedByTokenId { get; private set; }

    /// <summary>IP lúc cấp token — phục vụ điều tra sự cố.</summary>
    public string? CreatedByIp { get; private set; }

    public bool IsRevoked => RevokedAt != null;
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsActive => !IsRevoked && !IsExpired;

    // EF constructor
    protected RefreshToken() { }

    public static RefreshToken Issue(Guid travelerId, string tokenHash, DateTime expiresAtUtc, string? createdByIp)
    {
        if (travelerId == Guid.Empty)
            throw new ArgumentException("TravelerId is required", nameof(travelerId));
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("TokenHash is required", nameof(tokenHash));

        return new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            TravelerId = travelerId,
            TokenHash = tokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAtUtc,
            CreatedByIp = createdByIp
        };
    }

    /// <summary>Thu hồi token. Gọi lần thứ hai là no-op (idempotent).</summary>
    public void Revoke(Guid? replacedByTokenId = null)
    {
        if (IsRevoked) return;
        RevokedAt = DateTime.UtcNow;
        ReplacedByTokenId = replacedByTokenId;
    }
}
```

> `Guid.CreateVersion7()` có sẵn từ .NET 9 — dự án dùng .NET 10 nên dùng được ngay. Đây là UUID sắp xếp theo thời gian, tránh phân mảnh B-tree (xem HIGH-6 / TASK-15).

### Bước 3.2 — TẠO `backend/Application/Interfaces/Repositories/IRefreshTokenRepository.cs`

```csharp
using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface IRefreshTokenRepository
{
    /// <summary>Tìm theo hash, KHÔNG lọc trạng thái — cần bản ghi đã thu hồi để phát hiện token reuse.</summary>
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);

    Task AddAsync(RefreshToken token, CancellationToken ct = default);

    /// <summary>Lưu các thay đổi đang được EF theo dõi (revoke, rotation).</summary>
    Task SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Thu hồi MỌI token còn hiệu lực của một traveler (logout-all, đổi mật khẩu, phát hiện token reuse).</summary>
    Task RevokeAllForTravelerAsync(Guid travelerId, CancellationToken ct = default);

    /// <summary>Xoá vĩnh viễn các token đã hết hạn trước mốc thời gian. Trả về số bản ghi đã xoá.</summary>
    Task<int> DeleteExpiredBeforeAsync(DateTime cutoffUtc, CancellationToken ct = default);
}
```

### Bước 3.3 — TẠO `backend/Infrastructure/Repositories/RefreshTokenRepository.cs`

```csharp
using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ApplicationDbContext _db;

    public RefreshTokenRepository(ApplicationDbContext db) => _db = db;

    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default) =>
        _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public async Task AddAsync(RefreshToken token, CancellationToken ct = default)
    {
        _db.RefreshTokens.Add(token);
        await Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

    public async Task RevokeAllForTravelerAsync(Guid travelerId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        await _db.RefreshTokens
            .Where(t => t.TravelerId == travelerId && t.RevokedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
    }

    public Task<int> DeleteExpiredBeforeAsync(DateTime cutoffUtc, CancellationToken ct = default) =>
        _db.RefreshTokens.Where(t => t.ExpiresAt < cutoffUtc).ExecuteDeleteAsync(ct);
}
```

> `AddAsync` cố tình **không** gọi `SaveChangesAsync` — TASK-06 cần gộp nhiều thao tác (revoke cũ + add mới) vào **một** lần save để đảm bảo nguyên tử.
> `ExecuteUpdateAsync` bỏ qua change-tracker; sau khi gọi nó, đừng dựa vào entity đang tracked của cùng bảng trong cùng request.

### Bước 3.4 — `ApplicationDbContext.cs`: thêm DbSet

Tìm dòng 35 (`public DbSet<HanoiKnowledge> HanoiKnowledges => Set<HanoiKnowledge>();`).

**BEFORE**:
```csharp
    public DbSet<HanoiKnowledge> HanoiKnowledges => Set<HanoiKnowledge>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
```

**AFTER**:
```csharp
    public DbSet<HanoiKnowledge> HanoiKnowledges => Set<HanoiKnowledge>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
```

### Bước 3.5 — `ApplicationDbContext.cs`: thêm cấu hình entity

Đi tới **cuối** `OnModelCreating` — ngay sau khối `modelBuilder.Entity<HanoiKnowledge>(e => { ... });` và **trước** dấu `}` đóng method.

**BEFORE** (phần cuối file):
```csharp
            e.HasIndex(x => x.Category).HasDatabaseName("idx_hanoi_knowledge_category")
                .HasFilter("is_active = true");
        });
    }
}
```

**AFTER**:
```csharp
            e.HasIndex(x => x.Category).HasDatabaseName("idx_hanoi_knowledge_category")
                .HasFilter("is_active = true");
        });

        // ── RefreshToken ────────────────────────────────────────
        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TravelerId).HasColumnName("traveler_id").IsRequired();
            e.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at").IsRequired();
            e.Property(x => x.RevokedAt).HasColumnName("revoked_at");
            e.Property(x => x.ReplacedByTokenId).HasColumnName("replaced_by_token_id");
            e.Property(x => x.CreatedByIp).HasColumnName("created_by_ip").HasMaxLength(45);

            // Thuộc tính tính toán — không map xuống cột
            e.Ignore(x => x.IsRevoked);
            e.Ignore(x => x.IsExpired);
            e.Ignore(x => x.IsActive);

            e.HasIndex(x => x.TokenHash).IsUnique()
             .HasDatabaseName("idx_refresh_tokens_token_hash");
            e.HasIndex(x => x.TravelerId)
             .HasDatabaseName("idx_refresh_tokens_traveler_id");
            e.HasIndex(x => x.ExpiresAt)
             .HasDatabaseName("idx_refresh_tokens_expires_at");

            e.HasOne<Traveler>()
             .WithMany()
             .HasForeignKey(x => x.TravelerId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
```

> `HasMaxLength(45)` cho IP đủ cho IPv6 dạng đầy đủ (45 ký tự).
> ⚠️ **Bắt buộc có `e.Ignore(...)`** cho 3 property tính toán, nếu không EF sẽ cố tạo cột `is_revoked`, `is_expired`, `is_active`.

### Bước 3.6 — `WebApi/Program.cs`: đăng ký DI

Tìm dòng 92 (`builder.Services.AddScoped<ITranslationRepository, TranslationRepository>();`).

**BEFORE**:
```csharp
    builder.Services.AddScoped<ITranslationRepository, TranslationRepository>();
    builder.Services.AddScoped<Application.Interfaces.Persistence.IUnitOfWork, Infrastructure.Persistence.UnitOfWork>();
```

**AFTER**:
```csharp
    builder.Services.AddScoped<ITranslationRepository, TranslationRepository>();
    builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
    builder.Services.AddScoped<Application.Interfaces.Persistence.IUnitOfWork, Infrastructure.Persistence.UnitOfWork>();
```

> `using Application.Interfaces.Repositories;` (dòng 5) và `using Infrastructure.Repositories;` (dòng 8) đã có sẵn — không cần thêm.

### Bước 3.7 — Sinh migration

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet ef migrations add AddRefreshTokens --project Infrastructure --startup-project WebApi
```

Mở file `Infrastructure/Migrations/<timestamp>_AddRefreshTokens.cs` và **đọc kỹ**. Nội dung hợp lệ phải:
- ✅ `migrationBuilder.CreateTable(name: "refresh_tokens", ...)` với đúng 8 cột
- ✅ 3 `CreateIndex`, trong đó `idx_refresh_tokens_token_hash` có `unique: true`
- ✅ 1 `AddForeignKey` tới `travelers` với `onDelete: ReferentialAction.Cascade`
- ❌ **KHÔNG** được có `DropTable`, `DropColumn`, `AlterColumn` trên bất kỳ bảng nào khác

> Nếu migration đụng tới bảng khác → model snapshot đang lệch với DB. **DỪNG LẠI**, ghi `FINDINGS.md`, báo người dùng. Không tự ý xoá dòng.

### Bước 3.8 — Áp dụng migration

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose up -d db
Start-Sleep -Seconds 10
cd backend
dotnet ef database update --project Infrastructure --startup-project WebApi
```

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Quên `e.Ignore(...)` 3 property | Migration tạo cột thừa `is_active`… | Làm đúng Bước 3.5 |
| Lưu token **thô** vào DB | DB leak = chiếm mọi phiên đăng nhập | Cột tên `token_hash`, chỉ nhận đầu ra của `HashRefreshToken` |
| `AddAsync` tự gọi `SaveChangesAsync` | Rotation mất tính nguyên tử | Giữ nguyên như Bước 3.3 |
| Quên index unique trên `token_hash` | Lookup chậm + không chặn được trùng | Kiểm tra migration Bước 3.7 |
| Đặt FK `OnDelete: Restrict` | Không xoá được traveler | Dùng `Cascade` |
| `GetByHashAsync` lọc `IsActive` | Không phát hiện được token reuse | Trả về **mọi** trạng thái |

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet ef migrations remove --project Infrastructure --startup-project WebApi
cd ..
git checkout -- backend/Infrastructure/Persistence/ApplicationDbContext.cs backend/WebApi/Program.cs
Remove-Item backend/Domain/Entities/RefreshToken.cs
Remove-Item backend/Application/Interfaces/Repositories/IRefreshTokenRepository.cs
Remove-Item backend/Infrastructure/Repositories/RefreshTokenRepository.cs
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build & migration

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

dotnet ef migrations list --project Infrastructure --startup-project WebApi
# → dòng cuối là <timestamp>_AddRefreshTokens (Applied)
```

### 6.2 Kiểm tra schema thật trong Postgres

```powershell
docker exec -it vitale_db psql -U postgres -d vitale_db -c "\d refresh_tokens"
```

Kết quả phải có:
- Cột: `id`, `traveler_id`, `token_hash` (`character varying(64)`, NOT NULL), `created_at`, `expires_at`, `revoked_at`, `replaced_by_token_id`, `created_by_ip`
- Index: `idx_refresh_tokens_token_hash` **UNIQUE**, `idx_refresh_tokens_traveler_id`, `idx_refresh_tokens_expires_at`
- FK: `traveler_id → travelers(id) ON DELETE CASCADE`
- **Không** có cột `is_active` / `is_revoked` / `is_expired`

### 6.3 Model snapshot khớp DB

```powershell
dotnet ef migrations add __TempCheck --project Infrastructure --startup-project WebApi
```
Mở file `__TempCheck` vừa sinh: `Up()` và `Down()` phải **RỖNG**. Sau đó xoá ngay:
```powershell
dotnet ef migrations remove --project Infrastructure --startup-project WebApi
```
> Nếu `__TempCheck` không rỗng → còn lệch model, phải xử lý trước khi commit.

### 6.4 Test entity (BẮT BUỘC tạo)

Tạo `backend/Domain.Tests/Entities/RefreshTokenTests.cs`:

```csharp
using Domain.Entities;

namespace Domain.Tests.Entities;

public class RefreshTokenTests
{
    private static RefreshToken Make(int daysValid = 30) =>
        RefreshToken.Issue(Guid.NewGuid(), new string('A', 64), DateTime.UtcNow.AddDays(daysValid), "127.0.0.1");

    [Fact]
    public void Issue_CreatesActiveToken()
    {
        var t = Make();
        Assert.True(t.IsActive);
        Assert.False(t.IsRevoked);
        Assert.False(t.IsExpired);
        Assert.NotEqual(Guid.Empty, t.Id);
    }

    [Fact]
    public void Issue_Throws_OnEmptyTravelerId() =>
        Assert.Throws<ArgumentException>(() =>
            RefreshToken.Issue(Guid.Empty, "hash", DateTime.UtcNow.AddDays(1), null));

    [Fact]
    public void Issue_Throws_OnBlankHash() =>
        Assert.Throws<ArgumentException>(() =>
            RefreshToken.Issue(Guid.NewGuid(), "   ", DateTime.UtcNow.AddDays(1), null));

    [Fact]
    public void Revoke_MakesInactive_AndRecordsSuccessor()
    {
        var t = Make();
        var next = Guid.NewGuid();

        t.Revoke(next);

        Assert.True(t.IsRevoked);
        Assert.False(t.IsActive);
        Assert.Equal(next, t.ReplacedByTokenId);
    }

    [Fact]
    public void Revoke_IsIdempotent()
    {
        var t = Make();
        t.Revoke();
        var firstRevokedAt = t.RevokedAt;

        t.Revoke(Guid.NewGuid());

        Assert.Equal(firstRevokedAt, t.RevokedAt);
        Assert.Null(t.ReplacedByTokenId);
    }

    [Fact]
    public void ExpiredToken_IsNotActive()
    {
        var t = RefreshToken.Issue(Guid.NewGuid(), "hash", DateTime.UtcNow.AddSeconds(-1), null);
        Assert.True(t.IsExpired);
        Assert.False(t.IsActive);
    }
}
```

```powershell
dotnet test Domain.Tests/Domain.Tests.csproj --filter "FullyQualifiedName~RefreshTokenTests"
# → Passed! 6 passed, 0 failed
```

### 6.5 Không được làm hỏng gì

```powershell
dotnet test backend.slnx
# → số test failed KHÔNG tăng so với sau TASK-03
```

---

## 7. Commit

```
feat(auth): persist refresh tokens with rotation metadata

Adds the storage layer the refresh flow needs. The vitale_refresh_token
cookie was previously issued but never stored or checked server-side, so
tokens could not be validated or revoked.

- Domain entity RefreshToken (SHA-256 hash only, never the raw token),
  with Revoke() and ReplacedByTokenId for rotation chains
- IRefreshTokenRepository port + EF adapter (lookup by hash, revoke-all,
  expired cleanup)
- refresh_tokens table with unique index on token_hash and
  ON DELETE CASCADE to travelers
- Register the repository in the composition root

Wiring into AuthController follows in TASK-06.

Refs: CRITICAL-1
```
