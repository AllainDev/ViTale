# TASK-16 — Squash migrations + dọn file SQL thủ công

| | |
|---|---|
| **Mức độ** | 🟡 MEDIUM |
| **Nhóm** | Database |
| **Phụ thuộc** | TASK-15 |
| **Ước lượng** | 2 giờ |

> ⚠️ **Chỉ làm được vì dự án chưa lên production.** Nếu đã có dữ liệu thật, DỪNG và báo người dùng.

---

## 1. Vấn đề

`backend/Infrastructure/Migrations/` hiện có **14 migration** cộng dồn qua 2 tuần phát triển, cộng thêm:

| File | Vấn đề |
|---|---|
| `20260713192414_TightenRelationsAndFptHani.sql` | SQL rời, **tên khác** file `.cs` cùng timestamp (`...Hani.sql` vs `...Hanoi.cs`) — dễ nhầm |
| `TightenRelationsAndFptHani.sql` | Bản sao thứ hai của chính file trên, ở thư mục gốc `Migrations/` |
| `apply_bug_fixes.sql` | Script chạy tay qua `psql`: `DELETE`/`UPDATE`/`INSERT` trực tiếp, **không có audit trail**, gây lệch dữ liệu giữa các môi trường (LOW-2) |
| Migration `20260713192414` | `CREATE INDEX` không `CONCURRENTLY`, nằm trong transaction ⇒ khoá ghi bảng (HIGH-5) |

Sau TASK-15, model snapshot đã lệch với migration cũ (UUIDv7 + bỏ varchar). Cách sạch nhất: **xoá hết và sinh lại một `InitialCreate` duy nhất**.

---

## 2. File bị ảnh hưởng

- `backend/Infrastructure/Migrations/` — **xoá toàn bộ, sinh lại**
- `backend/Infrastructure/Persistence/DatabaseSeeder.cs` — tiếp nhận nội dung của `apply_bug_fixes.sql`

---

## 3. Các bước thực hiện

### Bước 3.0 — KIỂM TRA ĐIỀU KIỆN (dừng lại nếu không thoả)

Trả lời **bằng chứng**, không bằng cảm tính:

```powershell
docker exec -it vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) FROM travelers WHERE NOT is_anonymous;"
docker exec -it vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) FROM checkin_records;"
docker exec -it vitale_db psql -U postgres -d vitale_db -c "SELECT count(*) FROM doll_tokens WHERE user_id IS NOT NULL;"
```

- Nếu có **bất kỳ** dữ liệu người dùng thật (không phải seed) → **DỪNG**, ghi `FINDINGS.md`, báo người dùng.
- Nếu chỉ có dữ liệu seed / test → tiếp tục.

### Bước 3.1 — Sao lưu

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -b backup/pre-squash-migrations
git checkout -b fix/task-16-squash-migrations

# Dump schema + dữ liệu hiện tại để đối chiếu về sau
docker exec vitale_db pg_dump -U postgres -d vitale_db --schema-only > backend\_schema-before.sql
docker exec vitale_db pg_dump -U postgres -d vitale_db --data-only   > backend\_data-before.sql
```

### Bước 3.2 — Chuyển `apply_bug_fixes.sql` thành seed có kiểm soát (LOW-2)

`apply_bug_fixes.sql` phần 2 (dòng 58 trở đi) làm 4 việc với dữ liệu:
1. Xoá checkpoint vùng `Home` / `School` và checkpoint tên `Nhà của bạn`
2. Xoá 10 checkpoint test có id bắt đầu `55555555-0000-0000-0000-`
3. Đổi `region = 'Ha Noi'` thành `'Hà Nội'`
4. Chèn checkpoint `Trường ĐH FPT` với id cố định `44444444-0000-0000-0000-000000000002`

Vì ta dựng lại DB từ đầu, **kết quả cuối cùng** mới quan trọng, không phải các bước sửa chữa. Mở `DatabaseSeeder.cs` và đảm bảo seed sinh thẳng ra trạng thái đúng:

- ✅ **Không** seed checkpoint nào có `region` là `Home`, `School`, hay `Ha Noi` (không dấu)
- ✅ **Không** seed checkpoint tên `Nhà của bạn`
- ✅ **Không** seed các id `55555555-0000-0000-0000-*`
- ✅ **Có** seed checkpoint `Trường ĐH FPT`, id `44444444-0000-0000-0000-000000000002`, lat `21.022320622035508`, lng `105.52057995771676`, radius `500`, region `Hà Nội`, `is_active = true`

Mọi checkpoint khác đặt `region = 'Hà Nội'` (có dấu).

> Id cố định của checkpoint FPT phải giữ nguyên vì các QR token đã in có thể tham chiếu tới nó.

### Bước 3.3 — Xoá toàn bộ migration cũ

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend\Infrastructure
Remove-Item -Recurse -Force Migrations
```

Xoá luôn 3 file SQL thủ công (đã được `DatabaseSeeder` thay thế):
- `Migrations/20260713192414_TightenRelationsAndFptHani.sql`
- `Migrations/TightenRelationsAndFptHani.sql`
- `Migrations/apply_bug_fixes.sql`

(cả ba nằm trong thư mục vừa xoá — xác nhận lại bằng `git status`)

### Bước 3.4 — Sinh lại một migration duy nhất

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet ef migrations add InitialCreate --project Infrastructure --startup-project WebApi
```

### Bước 3.5 — Thêm `CONCURRENTLY` cho các index không thiết yếu (HIGH-5)

Mở `Infrastructure/Migrations/<timestamp>_InitialCreate.cs`.

Với migration `InitialCreate` (bảng vừa tạo còn rỗng), `CREATE INDEX` thường **không cần** `CONCURRENTLY` — bảng rỗng thì không khoá ai cả. Nhưng để lập chuẩn cho **các migration sau**, thêm ghi chú vào đầu file:

```csharp
/// <summary>
/// QUY TẮC CHO MỌI MIGRATION SAU NÀY:
///
/// Thêm index vào bảng ĐÃ CÓ DỮ LIỆU trên PostgreSQL phải dùng CONCURRENTLY,
/// vì CREATE INDEX thường khoá ghi toàn bảng suốt thời gian build index.
///
/// CONCURRENTLY KHÔNG chạy được trong transaction, mà EF Core mặc định bọc
/// mỗi migration trong một transaction. Vì vậy phải tách riêng:
///
///     protected override void Up(MigrationBuilder migrationBuilder)
///     {
///         migrationBuilder.Sql(
///             "CREATE INDEX CONCURRENTLY IF NOT EXISTS idx_foo ON foo (bar);",
///             suppressTransaction: true);
///     }
///
/// Migration chứa CONCURRENTLY phải đứng MỘT MÌNH — không gộp chung thao tác
/// khác, vì nếu lỗi sẽ không rollback được và để lại index ở trạng thái INVALID.
/// Dọn index hỏng: DROP INDEX CONCURRENTLY IF EXISTS idx_foo;
/// </summary>
```

### Bước 3.6 — Dựng lại DB từ con số không

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose down -v          # XOÁ volume — mọi dữ liệu biến mất
docker compose up -d db
Start-Sleep -Seconds 15

cd backend
dotnet ef database update --project Infrastructure --startup-project WebApi

# Seed
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:RUN_MIGRATIONS_ON_STARTUP = "true"
dotnet run --project WebApi
# Chờ log "Seed complete." rồi Ctrl+C
```

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Làm khi đã có dữ liệu production | **Mất sạch dữ liệu** | Bước 3.0, có bằng chứng |
| Quên chuyển `apply_bug_fixes.sql` vào seeder | Checkpoint `Trường ĐH FPT` biến mất, QR đã in vô dụng | Bước 3.2 |
| Đổi id checkpoint FPT | QR đã in trỏ vào id không tồn tại | Giữ `44444444-0000-0000-0000-000000000002` |
| Sửa migration sinh ra bằng tay | Lệch với model snapshot | Chỉ thêm **comment**, không đổi code |
| Quên `docker compose down -v` | DB cũ còn `__EFMigrationsHistory` với migration không còn tồn tại ⇒ `dotnet ef database update` lỗi | Bước 3.6 |
| Push force lên `main` khi có người khác đang làm | Mất công việc của họ | Thông báo team trước |
| Dùng `CONCURRENTLY` **trong** transaction | `ERROR: CREATE INDEX CONCURRENTLY cannot run inside a transaction block` | `suppressTransaction: true` |

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout backup/pre-squash-migrations
docker compose down -v
docker compose up -d db
Start-Sleep -Seconds 15
cd backend
dotnet ef database update --project Infrastructure --startup-project WebApi
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Chỉ còn một migration

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet ef migrations list --project Infrastructure --startup-project WebApi
# → đúng MỘT dòng: <timestamp>_InitialCreate (Applied)

Get-ChildItem Infrastructure\Migrations -Filter *.sql
# → RỖNG (không còn file SQL thủ công)
```

### 6.2 Model snapshot khớp DB

```powershell
dotnet ef migrations add __TempCheck --project Infrastructure --startup-project WebApi
```
`Up()` và `Down()` của `__TempCheck` phải **RỖNG**. Rồi:
```powershell
dotnet ef migrations remove --project Infrastructure --startup-project WebApi
```

### 6.3 Kiểu cột đúng như thiết kế

```powershell
docker exec -it vitale_db psql -U postgres -d vitale_db -c `
  "SELECT table_name, column_name, data_type, character_maximum_length
     FROM information_schema.columns
    WHERE table_schema='public' AND data_type LIKE '%char%'
    ORDER BY table_name, column_name;"
```
KỲ VỌNG: **chỉ** `refresh_tokens.token_hash` có `character varying(64)`. Mọi cột chuỗi khác là `text`.

### 6.4 Dữ liệu seed đúng trạng thái cuối

```powershell
docker exec -it vitale_db psql -U postgres -d vitale_db -c `
  "SELECT id, name, region, is_active FROM checkpoints ORDER BY name;"
```
KỲ VỌNG:
- ✅ Có dòng `Trường ĐH FPT` với id `44444444-0000-0000-0000-000000000002`
- ❌ Không có `region` nào là `Home`, `School`, hoặc `Ha Noi` (không dấu)
- ❌ Không có checkpoint tên `Nhà của bạn`
- ❌ Không có id nào khớp `55555555-0000-0000-0000-%`

### 6.5 So sánh schema trước / sau

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker exec vitale_db pg_dump -U postgres -d vitale_db --schema-only > backend\_schema-after.sql
code --diff backend\_schema-before.sql backend\_schema-after.sql
```
Khác biệt **được phép**: `varchar(n)` → `text`, thêm bảng `refresh_tokens`, thay đổi tên index.
Khác biệt **KHÔNG được phép**: thiếu bảng, thiếu cột, thiếu foreign key, thiếu index unique.

Sau khi đối chiếu xong:
```powershell
Remove-Item backend\_schema-before.sql, backend\_schema-after.sql, backend\_data-before.sql
```

### 6.6 Ứng dụng chạy đầy đủ

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose up -d
Start-Sleep -Seconds 60

curl.exe -i http://localhost:5000/health              # → 200
curl.exe -s http://localhost:5000/api/v1/collections  # → mảng JSON, không rỗng

cd backend
dotnet test backend.slnx
# → số failed KHÔNG tăng
```

### 6.7 UUIDv7 đang được ghi vào DB thật

Đăng nhập rồi check-in một lần, sau đó:
```powershell
docker exec -it vitale_db psql -U postgres -d vitale_db -c `
  "SELECT id FROM checkin_records ORDER BY checkin_at DESC LIMIT 3;"
```
KỲ VỌNG: ký tự đầu của nhóm thứ ba trong uuid là **`7`** (ví dụ `0199...-7abc-...`) — đó là version nibble của UUIDv7.

---

## 7. Commit

```
build(db): squash migrations into a single InitialCreate

Fourteen incremental migrations had accumulated, two of them duplicated as
loose .sql files whose names did not even match their .cs counterparts, plus
apply_bug_fixes.sql — a hand-run psql script whose DELETE/UPDATE/INSERT left
no audit trail and drifted between environments.

- Regenerate one InitialCreate from the current model (includes the UUIDv7
  and text-column changes from TASK-15 and the refresh_tokens table)
- Fold the data fixes from apply_bug_fixes.sql into DatabaseSeeder, keeping
  the fixed id of the "Trường ĐH FPT" checkpoint so printed QR codes keep
  resolving
- Delete the three hand-maintained .sql files
- Document the CREATE INDEX CONCURRENTLY + suppressTransaction rule for
  future migrations

Safe because the project has not shipped to production; verified no
non-seed data exists before running.

Refs: HIGH-5, MEDIUM-3 (n/a), LOW-2
```
