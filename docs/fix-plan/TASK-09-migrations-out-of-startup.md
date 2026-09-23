# TASK-09 — Tách EF migration ra khỏi Startup

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Deploy |
| **Phụ thuộc** | Không |
| **Ước lượng** | 1 giờ |

---

## 1. Vấn đề

`backend/WebApi/Program.cs` dòng 245–254:

```csharp
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(db, app.Environment.IsDevelopment());
}
```

Chạy migration lúc khởi động gây:
- **Race condition khi scale-out**: 3 instance khởi động cùng lúc → 3 tiến trình `MigrateAsync` song song → khoá bảng, một số instance crash, schema có thể hỏng.
- **Không rollback được**: migration đã chạy nhưng app lỗi → DB mới + code cũ.
- **Khởi động chậm & mờ**: lỗi migration bị lẫn vào log khởi động.
- App cần quyền **DDL** trên DB ở mọi lúc, thay vì chỉ lúc deploy.

---

## 2. File bị ảnh hưởng

| File | Thay đổi |
|---|---|
| `backend/WebApi/Program.cs` | Thay khối auto-migrate |
| `.env.example` | Thêm `RUN_MIGRATIONS_ON_STARTUP` |
| `scripts/migrate.ps1` | **TẠO MỚI** |
| `scripts/migrate.sh` | **TẠO MỚI** |

---

## 3. Các bước thực hiện

### Bước 3.1 — `Program.cs`

**BEFORE** (dòng 242–254):
```csharp
    // ──────────────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ── Auto-migrate and seed on startup ────────────────────────────────────
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Log.Information("Running EF Core migrations...");
        await db.Database.MigrateAsync();
        Log.Information("Migrations complete. Running seed data...");
        await DatabaseSeeder.SeedAsync(db, app.Environment.IsDevelopment());
        Log.Information("Seed complete.");
    }
```

**AFTER**:
```csharp
    // ──────────────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ── Database migration ──────────────────────────────────────────────────
    // Migration KHÔNG chạy lúc khởi động ở Production: nhiều instance cùng
    // khởi động sẽ đua nhau chạy DDL và khoá bảng. Ở prod, migration là một
    // bước RIÊNG trong CI/CD (xem scripts/migrate.ps1 và scripts/migrate.sh).
    //
    // Bật bằng cờ:
    //   RUN_MIGRATIONS_ON_STARTUP=true   → chạy migrate + seed rồi mới phục vụ
    //   RUN_MIGRATIONS_ON_STARTUP=false  → chỉ KIỂM TRA, thiếu migration thì dừng
    //   (không đặt)                      → true ở Development, false ở nơi khác
    var runMigrationsRaw = Environment.GetEnvironmentVariable("RUN_MIGRATIONS_ON_STARTUP");
    var runMigrations = string.IsNullOrWhiteSpace(runMigrationsRaw)
        ? app.Environment.IsDevelopment()
        : string.Equals(runMigrationsRaw, "true", StringComparison.OrdinalIgnoreCase);

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (runMigrations)
        {
            Log.Information("RUN_MIGRATIONS_ON_STARTUP is enabled — applying EF Core migrations...");
            await db.Database.MigrateAsync();
            Log.Information("Migrations complete. Running seed data...");
            await DatabaseSeeder.SeedAsync(db, app.Environment.IsDevelopment());
            Log.Information("Seed complete.");
        }
        else
        {
            // Fail fast: thà không khởi động còn hơn chạy code mới trên schema cũ.
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
            if (pending.Count > 0)
            {
                Log.Fatal(
                    "Database schema is out of date. {Count} migration(s) pending: {Pending}. " +
                    "Run the migration job before starting the API.",
                    pending.Count, string.Join(", ", pending));
                throw new InvalidOperationException(
                    $"Pending EF Core migrations: {string.Join(", ", pending)}");
            }
            Log.Information("Database schema is up to date ({Applied} migrations applied).",
                (await db.Database.GetAppliedMigrationsAsync()).Count());
        }
    }
```

### Bước 3.2 — TẠO `scripts/migrate.ps1` (Windows / dev)

> ⚠️ **Bỏ hết dấu tiếng Việt trong comment khi tạo file này** — file `.ps1` phải là ASCII thuần (xem `AGENTS.md`). Windows PowerShell 5.1 đọc sai ký tự UTF-8 và báo lỗi cú pháp vô lý như `Unexpected token`. Sau khi tạo: `grep -nP '[^\x00-\x7F]' scripts/migrate.ps1` phải rỗng.

```powershell
#!/usr/bin/env pwsh
# ViTale — áp dụng EF Core migration như MỘT BƯỚC RIÊNG, không nằm trong app startup.
#
# Dùng:
#   .\scripts\migrate.ps1                 # áp dụng migration
#   .\scripts\migrate.ps1 -DryRun         # chỉ in SQL, không chạy
#   .\scripts\migrate.ps1 -ListPending    # liệt kê migration còn thiếu

param(
    [switch]$DryRun,
    [switch]$ListPending
)

$ErrorActionPreference = "Stop"
$backend = (Resolve-Path (Join-Path $PSScriptRoot "..\backend")).Path

Push-Location $backend
try {
    if (-not (Get-Command dotnet-ef -ErrorAction SilentlyContinue)) {
        Write-Host "Installing dotnet-ef 9.0.6..." -ForegroundColor Yellow
        dotnet tool install --global dotnet-ef --version 9.0.6
    }

    if ($ListPending) {
        dotnet ef migrations list --project Infrastructure --startup-project WebApi
        exit 0
    }

    if ($DryRun) {
        $out = Join-Path $backend "migration-preview.sql"
        Write-Host "Generating idempotent SQL to $out ..." -ForegroundColor Cyan
        dotnet ef migrations script --idempotent `
            --project Infrastructure --startup-project WebApi -o $out
        Write-Host "Review the file before applying. Nothing was changed." -ForegroundColor Green
        exit 0
    }

    Write-Host "Applying EF Core migrations..." -ForegroundColor Cyan
    dotnet ef database update --project Infrastructure --startup-project WebApi
    Write-Host "Migrations applied successfully." -ForegroundColor Green
}
finally {
    Pop-Location
}
```

### Bước 3.3 — TẠO `scripts/migrate.sh` (Linux / CI / VPS)

```bash
#!/usr/bin/env bash
# ViTale — áp dụng EF Core migration như một bước riêng trong CI/CD.
# Yêu cầu: DB_CONNECTION_STRING đã được export.
set -euo pipefail

BACKEND_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../backend" && pwd)"
cd "$BACKEND_DIR"

: "${DB_CONNECTION_STRING:?DB_CONNECTION_STRING must be set}"
: "${JWT_SECRET:?JWT_SECRET must be set (Program.cs validates it at startup)}"

if ! command -v dotnet-ef >/dev/null 2>&1; then
  echo ">> installing dotnet-ef"
  dotnet tool install --global dotnet-ef --version 9.0.6
  export PATH="$PATH:$HOME/.dotnet/tools"
fi

echo ">> pending migrations:"
dotnet ef migrations list --project Infrastructure --startup-project WebApi

echo ">> applying migrations"
dotnet ef database update --project Infrastructure --startup-project WebApi

echo ">> done"
```

> Trên Windows nhớ đánh dấu file là thực thi khi commit:
> `git update-index --chmod=+x scripts/migrate.sh`

### Bước 3.4 — `.env.example`

Thêm vào cuối khối `# ── DATABASE ──`:

```env
# Chạy EF Core migration lúc khởi động API?
#   true  → migrate + seed rồi mới phục vụ request (TIỆN cho dev một instance)
#   false → chỉ kiểm tra; còn migration chưa áp dụng thì API TỪ CHỐI khởi động
# Không đặt: mặc định true ở Development, false ở mọi môi trường khác.
# ⚠️ Ở production LUÔN để false và chạy scripts/migrate.sh trong pipeline deploy.
RUN_MIGRATIONS_ON_STARTUP=
```

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Xoá luôn `DatabaseSeeder` | Dev mất dữ liệu mẫu, test E2E vỡ | Seed vẫn chạy khi `runMigrations = true` |
| Đặt `RUN_MIGRATIONS_ON_STARTUP=true` ở production | Race condition quay lại nguyên vẹn | `docker-compose.prod.yml` phải để `false` |
| Bỏ nhánh kiểm tra pending, chỉ log cảnh báo | Code mới chạy trên schema cũ ⇒ lỗi runtime khó lần | Giữ `throw` |
| Quên chạy migrate khi deploy | API không khởi động (đúng như thiết kế) — nhưng phải biết trước | Thêm bước migrate vào pipeline **trước** bước start |
| Chạy `migrate.sh` song song từ nhiều runner | Vẫn đua nhau | Pipeline chỉ chạy đúng **một** job migrate |

### Tác động tới docker-compose dev

`docker-compose.yml` đang đặt `ASPNETCORE_ENVIRONMENT: Development` ⇒ mặc định `runMigrations = true` ⇒ **hành vi không đổi**, dev vẫn `docker compose up` là chạy được.
`docker-compose.prod.yml` đặt `Production` ⇒ mặc định `false` ⇒ **bắt buộc** thêm bước migrate vào quy trình deploy (xem Bước 3.3).

---

## 5. Rollback

```powershell
git checkout -- backend/WebApi/Program.cs .env.example
Remove-Item scripts/migrate.ps1, scripts/migrate.sh
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)
```

### 6.2 Chế độ dev (mặc định) vẫn chạy migrate

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose down -v          # xoá sạch volume DB
docker compose up -d db
Start-Sleep -Seconds 12
cd backend
$env:ASPNETCORE_ENVIRONMENT = "Development"
Remove-Item Env:RUN_MIGRATIONS_ON_STARTUP -ErrorAction SilentlyContinue
dotnet run --project WebApi
```
KỲ VỌNG trong log: `RUN_MIGRATIONS_ON_STARTUP is enabled — applying EF Core migrations...` rồi `Seed complete.` và API khởi động.

### 6.3 Chế độ prod TỪ CHỐI khởi động khi thiếu migration

```powershell
# Tạo tình huống thiếu migration: hạ 1 bậc
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet ef migrations list --project Infrastructure --startup-project WebApi
# Ghi lại tên migration ÁP CHÓT, rồi:
dotnet ef database update <TenMigrationApChot> --project Infrastructure --startup-project WebApi

$env:RUN_MIGRATIONS_ON_STARTUP = "false"
dotnet run --project WebApi
```
KỲ VỌNG: API **không khởi động**, log `Database schema is out of date. 1 migration(s) pending: ...`.

Khôi phục:
```powershell
.\..\scripts\migrate.ps1
dotnet run --project WebApi
# → "Database schema is up to date (N migrations applied)."
Remove-Item Env:RUN_MIGRATIONS_ON_STARTUP
```

### 6.4 Script hoạt động

```powershell
cd C:\Users\Admin\Desktop\ViTale
.\scripts\migrate.ps1 -ListPending
# → in danh sách migration, cột (Applied)

.\scripts\migrate.ps1 -DryRun
# → sinh backend\migration-preview.sql, KHÔNG đổi DB
Remove-Item backend\migration-preview.sql
```

---

## 7. Commit

```
build: run EF migrations as a deploy step, not at app startup

MigrateAsync() ran inside Program.cs on every boot, so scaling to more
than one instance meant several processes racing to apply DDL, and a
failed release left new schema running against old code.

- RUN_MIGRATIONS_ON_STARTUP gates the behaviour (defaults to true only in
  Development)
- Outside Development the API checks for pending migrations and refuses to
  start rather than serving against a stale schema
- Add scripts/migrate.ps1 and scripts/migrate.sh for the deploy pipeline

Refs: HIGH-4
```
