# 00 — LUẬT THỰC THI (BẮT BUỘC)

Tài liệu này dành cho **AI agent** thực hiện các TASK. Vi phạm bất kỳ luật nào dưới đây = task bị coi là FAIL và phải làm lại.

---

## R1. Không làm gì ngoài phạm vi TASK

- Chỉ được sửa những file liệt kê trong mục `## 2. File bị ảnh hưởng` của TASK đang làm.
- **Cấm** "tiện tay" refactor, đổi tên biến, format lại file, sắp xếp lại `using`, xoá comment.
- Nếu phát hiện lỗi khác trong lúc làm → **ghi vào `docs/fix-plan/FINDINGS.md`**, KHÔNG tự sửa.

## R2. Không đoán — đọc file trước khi sửa

- Trước mỗi lần sửa: **đọc toàn bộ file** bằng công cụ đọc file, không dựa vào trí nhớ hay đoạn trích trong TASK.
- Đoạn `BEFORE` trong TASK là để **đối chiếu**. Nếu code thật khác `BEFORE` → **DỪNG LẠI**, ghi vào `FINDINGS.md`, báo người dùng. Không tự suy diễn.

## R3. Sửa bằng thay-thế-chuỗi-chính-xác

- Dùng thao tác tìm-và-thay-thế chuỗi khớp tuyệt đối (exact string replace), không viết lại cả file trừ khi TASK ghi rõ `TẠO FILE MỚI` hoặc `GHI ĐÈ TOÀN BỘ`.
- Khi tạo file mới: copy nguyên văn khối code trong TASK, không thêm/bớt.

## R4. Một TASK = một commit

```
git checkout -b fix/task-<NN>-<slug>
# ... sửa code ...
# ... chạy verify ...
git add -A
git commit -m "<message ghi trong TASK>"
```
- **Cấm** gộp nhiều TASK vào một commit.
- **Cấm** commit khi verify chưa PASS.

## R5. Verify là bắt buộc, không được bỏ qua

Mỗi TASK có mục `## 6. Kiểm chứng (Verify)`. Phải chạy **đủ** lệnh, dán output thật vào phần báo cáo.
Nếu một lệnh FAIL → sửa cho tới khi PASS. **Cấm** nói "đã xong" khi còn lệnh FAIL.

### Lệnh verify nền (chạy được ở mọi TASK backend)

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
dotnet test Application.Tests/Application.Tests.csproj
dotnet test Domain.Tests/Domain.Tests.csproj
```

### Lệnh verify nền (frontend)

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
npx tsc --noEmit
npm run build
npm test
```

## R6. Không được làm hỏng thứ đang chạy

Trước khi bắt đầu TASK đầu tiên, chạy **một lần** và lưu lại kết quả làm mốc:

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx        > ..\docs\fix-plan\_baseline-build.txt 2>&1
dotnet test  backend.slnx        > ..\docs\fix-plan\_baseline-test.txt  2>&1
cd ..\frontend
npx tsc --noEmit                 > ..\docs\fix-plan\_baseline-tsc.txt   2>&1
npm test                         > ..\docs\fix-plan\_baseline-jest.txt  2>&1
```

Sau mỗi TASK, so sánh: **số lỗi build phải = 0**, **số test fail phải ≤ mốc** (và giảm dần). Không được tăng.

## R7. Không tự ý nâng phiên bản package

- Chỉ thêm package với **đúng version ghi trong TASK**.
- ⚠️ `FluentAssertions` **bắt buộc pin 7.0.0**. Từ v8 trở lên là giấy phép thương mại có phí — dùng nhầm = rủi ro pháp lý.
- Không chạy `dotnet outdated`, `npm update`, `npm audit fix`.

## R8. Không đụng vào secret

- **Cấm** in/ghi/commit giá trị thật của biến môi trường.
- File `.env` **không bao giờ** được `git add`. `.env.example` chỉ chứa placeholder.

## R9. Không tự viết migration SQL bằng tay

- Migration phải sinh bằng `dotnet ef migrations add <Tên>`.
- Chỉ được sửa file migration sau khi sinh khi TASK ghi rõ, và chỉ đúng dòng được chỉ định.

## R10. Báo cáo sau mỗi TASK

Ghi vào `docs/fix-plan/PROGRESS.md` theo mẫu:

```markdown
## TASK-NN — <tên> — ✅ / ❌
- Commit: <sha>
- File đã sửa: <danh sách>
- Verify:
  - `dotnet build` → PASS (0 error, N warning)
  - `dotnet test`  → PASS (X passed, 0 failed)
- Phát sinh ngoài dự kiến: <không / mô tả>
```

---

## Ngữ cảnh môi trường (đã xác minh)

| Hạng mục | Giá trị |
|---|---|
| OS dev | Windows, đường dẫn gốc `C:\Users\Admin\Desktop\ViTale` |
| Backend | .NET 10, solution `backend/backend.slnx` (định dạng `.slnx`, **không phải `.sln`**) |
| EF Core | 9.0.6, provider `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.4 |
| Frontend | Next.js 16.2.9, React 19.2.4, Tailwind 4, Jest 30, Playwright 1.61 |
| DB | PostgreSQL 16 + PostGIS (container `vitale_db`) |
| Git | branch `main`, remote `https://github.com/AllainDev/ViTale.git` (**PUBLIC**) |
| Trạng thái triển khai | **Chưa lên production** — được phép breaking change & squash migration |

### Lệnh EF Core chuẩn cho repo này

Luôn chạy từ thư mục `backend`:

```powershell
dotnet ef migrations add <TenMigration> --project Infrastructure --startup-project WebApi
dotnet ef database update               --project Infrastructure --startup-project WebApi
dotnet ef migrations script --idempotent --project Infrastructure --startup-project WebApi -o migration.sql
```

Nếu `dotnet ef` chưa có: `dotnet tool install --global dotnet-ef --version 9.0.6`
