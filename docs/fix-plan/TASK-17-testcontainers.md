# TASK-17 — Testcontainers cho `HanoiKnowledgeServiceTests`

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Test |
| **Phụ thuộc** | TASK-03 |
| **Ước lượng** | 1.5 giờ |

---

## 1. Vấn đề

`backend/Application.Tests/Services/HanoiKnowledgeServiceTests.cs` dòng 21–22:

```csharp
    private const string DefaultConn =
        "Host=localhost;Port=5432;Database=vitale_db;Username=postgres;Password=vitale_dev_password";
```

Test **hardcode mật khẩu DB dev** và chạy thẳng vào **database dev đang dùng thật**. Hậu quả:
- Test ghi dữ liệu vào DB dev, làm bẩn môi trường làm việc.
- Máy chưa chạy `docker compose up -d db` ⇒ **8 test fail**, che lấp lỗi thật.
- CI không có Postgres ở `localhost:5432` ⇒ luôn đỏ.
- Mật khẩu nằm trong source code (dù là mật khẩu dev).
- Chạy song song hai lần test là đụng nhau.

Test **không thể** thay bằng EF InMemory: nó cần `tsvector @@ websearch_to_tsquery(...)` — chỉ PostgreSQL thật mới chạy được.

---

## 2. File bị ảnh hưởng

| File | Thay đổi |
|---|---|
| `backend/Application.Tests/Application.Tests.csproj` | Thêm 2 package |
| `backend/Application.Tests/Fixtures/PostgresFixture.cs` | **TẠO MỚI** |
| `backend/Application.Tests/Services/HanoiKnowledgeServiceTests.cs` | Dùng fixture |

---

## 3. Các bước thực hiện

### Bước 3.1 — Thêm package

**BEFORE** (`Application.Tests.csproj`, khối `PackageReference`):
```xml
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="9.0.1" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
```
**AFTER**:
```xml
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="9.0.1" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="Testcontainers.PostgreSql" Version="4.1.0" />
```

> `Testcontainers.PostgreSql` 4.1.0 tương thích .NET 8/9/10. **Không** dùng version mới hơn nếu chưa kiểm chứng.

### Bước 3.2 — TẠO `backend/Application.Tests/Fixtures/PostgresFixture.cs`

```csharp
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Application.Tests.Fixtures;

/// <summary>
/// Khởi động một container PostgreSQL riêng cho mỗi lần chạy test.
/// Mỗi collection dùng chung một container (tốn ~5 giây khởi động),
/// nhưng hoàn toàn tách biệt với DB dev của lập trình viên và với CI.
/// </summary>
public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgis/postgis:16-3.4-alpine")   // khớp docker-compose
        .WithDatabase("vitale_test")
        .WithUsername("postgres")
        .WithPassword("test_only_password")
        .WithCleanUp(true)
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        // Dựng schema bằng chính migration của dự án — test chạy trên
        // đúng schema mà production sẽ có.
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        return new ApplicationDbContext(options);
    }
}

/// <summary>
/// Gom các test class dùng chung một container để chỉ khởi động container một lần.
/// </summary>
[CollectionDefinition("postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture>;
```

### Bước 3.3 — Sửa `HanoiKnowledgeServiceTests.cs`

**BEFORE** (dòng 19–33):
```csharp
public class HanoiKnowledgeServiceTests
{
    private const string DefaultConn =
        "Host=localhost;Port=5432;Database=vitale_db;Username=postgres;Password=vitale_dev_password";

    private static string UniqueCategory(string suffix) => $"test_{Guid.NewGuid():N}_{suffix}";

    private static ApplicationDbContext CreateDbContext()
    {
        var conn = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING") ?? DefaultConn;
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(conn)
            .Options;
        return new ApplicationDbContext(options);
    }
```

**AFTER**:
```csharp
[Collection("postgres")]
public class HanoiKnowledgeServiceTests
{
    private readonly PostgresFixture _postgres;

    public HanoiKnowledgeServiceTests(PostgresFixture postgres) => _postgres = postgres;

    private static string UniqueCategory(string suffix) => $"test_{Guid.NewGuid():N}_{suffix}";

    private ApplicationDbContext CreateDbContext() => _postgres.CreateDbContext();
```

Thêm `using Application.Tests.Fixtures;` vào khối `using` ở đầu file.

> ⚠️ `CreateDbContext` chuyển từ `static` sang **instance method**. Nếu file có chỗ gọi `HanoiKnowledgeServiceTests.CreateDbContext()` theo kiểu static, sửa thành `CreateDbContext()`.
> Phần thân các `[Fact]` **giữ nguyên** — chúng đã gọi `CreateDbContext()` không tiền tố.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Dùng image `postgres:16-alpine` thay vì `postgis/postgis` | Migration tạo extension PostGIS sẽ fail | Giữ `postgis/postgis:16-3.4-alpine` |
| Không có `[CollectionDefinition]` | Mỗi test class khởi động một container ⇒ test chậm gấp nhiều lần | Bước 3.2 |
| Quên `[Collection("postgres")]` trên test class | `PostgresFixture` không được inject ⇒ lỗi constructor lúc chạy | Bước 3.3 |
| Máy chưa chạy Docker Desktop | Test fail với `Docker is either not running or misconfigured` | Bật Docker trước khi chạy test |
| Để `Guid.NewGuid()` trong `UniqueCategory` | **Đúng** — ở đây cần ngẫu nhiên, không phải UUIDv7 | Không đổi |
| Dùng `db.Database.EnsureCreated()` thay `MigrateAsync()` | Schema lệch với production | Giữ `MigrateAsync()` |

### Ghi chú cho CI

GitHub Actions runner mặc định **có sẵn Docker** ⇒ Testcontainers chạy được ngay, không cần khai báo `services:`. Nhưng phải tăng timeout cho job vì lần đầu phải kéo image (~150MB).

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- backend/Application.Tests
Remove-Item -Recurse backend/Application.Tests/Fixtures
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Không còn connection string hardcode

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
Select-String -Path Application.Tests\**\*.cs -Pattern "vitale_dev_password|Host=localhost"
# → phải RỖNG
```

### 6.2 Test chạy KHI DB dev đã TẮT (đây là điểm mấu chốt)

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose down          # tắt DB dev
docker ps                    # xác nhận vitale_db KHÔNG chạy

cd backend
dotnet test Application.Tests/Application.Tests.csproj --filter "FullyQualifiedName~HanoiKnowledgeServiceTests"
```
KỲ VỌNG: **Passed! 8 passed, 0 failed** — Testcontainers tự dựng Postgres riêng.
❌ Nếu fail với `Connection refused` ⇒ test vẫn trỏ vào DB dev, TASK chưa xong.

### 6.3 Container được dọn sạch

```powershell
docker ps -a | Select-String "postgis"
# → không còn container test nào sót lại sau khi test kết thúc
```

### 6.4 DB dev không bị ghi bẩn

```powershell
docker compose up -d db
Start-Sleep -Seconds 12
docker exec -it vitale_db psql -U postgres -d vitale_db -c `
  "SELECT count(*) FROM hanoi_knowledge WHERE category LIKE 'test_%';"
```
KỲ VỌNG: `0` (sau khi đã xoá dữ liệu rác do các lần chạy trước để lại — nếu có, xoá bằng `DELETE FROM hanoi_knowledge WHERE category LIKE 'test\_%';`).

Chạy lại test lần nữa rồi đếm lại → vẫn `0`.

### 6.5 Toàn bộ test suite

```powershell
dotnet test backend.slnx
# → số failed GIẢM (8 test Hanoi giờ luôn pass, không phụ thuộc môi trường)
```

---

## 7. Commit

```
test(infra): isolate the Hanoi knowledge tests with Testcontainers

The tests hardcoded the dev database password and ran against the shared
vitale_db, so they polluted the developer's database, failed whenever the
dev container was not running, and could never pass in CI. They cannot use
the EF InMemory provider because they exercise
tsvector @@ websearch_to_tsquery.

- Add Testcontainers.PostgreSql 4.1.0 (pinned)
- PostgresFixture starts one postgis/postgis:16-3.4-alpine container per run
  and applies the project's own migrations, shared via an xUnit collection
- HanoiKnowledgeServiceTests resolves its DbContext from the fixture

Refs: HIGH-8
```
