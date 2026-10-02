# PROGRESS — v2

## Mẫu (thêm một mục cho mỗi task, mới nhất ở TRÊN)
```markdown
## TASK-Vxx — <tên> — ✅ / ⏸️ / ❌
- Ngày:
- Commit: <hash>
- File đã sửa / tạo / xoá:
- Kiểm chứng: (bảng lệnh | kết quả thật)
- Lệch so với task + lý do:
- FINDINGS mới:
- Việc còn treo:
- Effort đề xuất cho task kế tiếp:
```

## TASK-V01 — Backend: chuẩn lỗi, nhật ký lỗi vào DB, khởi động an toàn — ✅
- Ngày: 2026-10-02
- Commit: <pending>
- File đã sửa / tạo / xoá:
  - TẠO: `backend/Domain/Exceptions/AppException.cs`, `backend/Domain/Entities/AppErrorLog.cs`
  - TẠO: `backend/Application/Interfaces/Services/IErrorLogWriter.cs`, `backend/Application/DTOs/System/ClientLogRequest.cs`
  - TẠO: `backend/Infrastructure/Services/ErrorLogWriter.cs`, `backend/Infrastructure/Services/MaintenanceCleanupService.cs`
  - TẠO: `backend/WebApi/Middleware/TraceIds.cs`, `backend/WebApi/Controllers/ClientLogsController.cs`
  - TẠO: `backend/WebApi.IntegrationTests/ErrorLoggingTests.cs` (7 tests)
  - TẠO: `backend/Infrastructure/Migrations/20261002103942_AddAppErrorLogs.cs` + Designer
  - SỬA: `backend/Application/Interfaces/Services/IStorageService.cs` (+IsConfigured)
  - SỬA: `backend/Infrastructure/Services/R2StorageService.cs` (Lazy<IAmazonS3>, IsConfigured, STORAGE_NOT_CONFIGURED)
  - SỬA: `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (+AppErrorLogs DbSet + config)
  - SỬA: `backend/Infrastructure/Infrastructure.csproj` (+Microsoft.Extensions.Hosting.Abstractions 9.0.6)
  - SỬA: `backend/WebApi/Middleware/ExceptionHandlingMiddleware.cs` (rewrite — AppException, OperationCanceled, ghi DB, IsDevelopment cho DEBUG_EXCEPTIONS)
  - SỬA: `backend/WebApi/Program.cs` (IErrorLogWriter, MaintenanceCleanupService, TraceId middleware, X-Trace-Id header, Serilog template, CORS WithExposedHeaders, ConfigureApiBehaviorOptions cho VALIDATION_ERROR shape, OrDummy helper cho OAuth, /api/v1/client-logs rate rule 20/60)
  - SỬA: `backend/WebApi/Controllers/AuthController.cs` (xoá DebugJwt — N-12)
  - SỬA: `backend/.dockerignore` (+.env, .env.*, *.db, *Tests/)
- Kiểm chứng:
  - `dotnet build backend.slnx` → 0 Error, 1 Warning (MSB3277 EF 9.0.1 vs 9.0.6 — đã có ở baseline)
  - `dotnet test WebApi.IntegrationTests --filter ErrorLogging|ErrorHandling` → 10/10 PASS
  - `dotnet test backend.slnx` → 170 passed (baseline 163 + 7 mới), 0 failed
  - `verify.ps1` → KẾT QUẢ: đạt công kiểm chứng nền. Không hồi quy.
  - `docker exec vitale_db psql \\d app_error_logs` → 14 cột + 3 index (PK + trace_id + created_at desc)
  - `grep debug-jwt` chỉ còn trong `ErrorLoggingTests.cs:142` (test xác nhận endpoint trả 404); production code đã sạch
  - `grep DEBUG_EXCEPTIONS ExceptionHandlingMiddleware.cs` nằm trong nhánh `_env.IsDevelopment()`
- Lệch so với task + lý do:
  - §5.1 test dùng `POST /api/v1/auth/register` body `{}` thay vì `/auth/login`. Lý do: rate limit `/auth/login` 5/60s/IP — thêm 1 call của V01 khiến `Register_Then_Login_SetsBothAuthCookies` (test cũ) đụng 429, hồi quy. `/auth/register` không có rule riêng → default 5000/60s, không đụng. Hai endpoint đều `[ApiController]` cùng shape.
  - Thêm package `Microsoft.Extensions.Hosting.Abstractions 9.0.6` (BackgroundService). Đã có Microsoft.Extensions.* 9.0.6 — không nâng version.
- FINDINGS mới: không có (chưa phát hiện vấn đề NGOÀI phạm vi task)
- Việc còn treo:
  - (chờ bạn) F-001: thu hồi 3 secret đã lộ (xem V-003 trong FINDINGS.md)
  - (chờ bạn) R2: kiểm CORS hoặc lifecycle rule trên Cloudflare dashboard
- Effort đề xuất cho task kế tiếp: V02 = **M** (frontend: thông báo lỗi + gửi log lỗi + trang lỗi/404)

## TASK-V00 — Khảo sát, ghi mốc, kiểm R2 — ✅
- Ngày: 2026-10-02
- Commit: cbffe39
- File đã sửa / tạo / xoá:
  - TẠO `docs/v2/V00-REPORT.md` (báo cáo khảo sát đầy đủ 14 giả định + Baseline + R2 + công cụ)
  - TẠO `docs/v2/FINDINGS.md` (4 mục V-001, V-002, V-003, V-004)
  - SỬA `docs/v2/PROGRESS.md` (entry này)
  - SỬA `AGENTS.md` (+4 dòng do chủ dự án thêm hôm 2026-10-02, gộp vào commit V00 theo yêu cầu)
- Kiểm chứng:
  - `powershell scripts/check-env.ps1` — 4 FAIL (3 secret lộ + Docker chưa bật lúc đầu); sau khi bật Docker còn 3 FAIL (secret) + 1 WARN
  - `powershell scripts/verify.ps1 -Baseline` — baseline PASS: `build_errors=0, test_passed=163, test_failed=0, tsc_errors=0, jest_passed=186, jest_failed=0`
  - `docker exec vitale_db psql … \d admin_users` — schema chỉ có 5 cột (id, username, password_hash, created_at) ⇒ baseline trước V03
  - `docker exec vitale_db psql … count(*)` — admin=1, token=1, model=2, doll=1, account=1
  - `python` so sánh 34 feature IDs giữa `vietnam-provinces-2025.json` và `vietnam-merged.geojson` — khớp 100%
- Lệch so với task + lý do:
  - `npm.cmd` không có ở Git Bash → dùng `powershell -NoProfile -Command` cho lệnh npm
- FINDINGS mới:
  - V-001 — MSB3277 EF Core Relational 9.0.1 vs 9.0.6 trong WebApi.IntegrationTests
  - V-002 — AI provider Groq-first thay vì MiniMax-first (check-env WARN)
  - V-003 — 3 secret đã lộ vẫn còn trong `.env` (≈ F-001 cũ)
  - V-004 — `DatabaseSeeder.cs:179-200` ghi đè `model_url` mỗi lần khởi động (N-23, blocker cho V07)
- Việc còn treo (CHỦ DỰ ÁN):
  - F-001 — thu hồi 3 secret đã lộ trong `.env` (SMTP password cũ, GROQ key cũ)
  - R2 — kiểm Cloudflare Dashboard: lifecycle rules, CORS, public URL
  - Quyết định provider chính (Groq-first hay MiniMax-first?)
- Effort đề xuất cho task kế tiếp: V01 = **M**

| Task | Trạng thái | Commit |
|---|---|---|
| V00 | ✅ | cbffe39 |
| V01 | ✅ | acc2b52 |
| V02 | ✅ | <pending> |
| V03 | ✅ | 4d51a12 |
| V04 | ⬜ | |
| V05 | ⬜ | |
| V06 | ⬜ | |
| V07 | ⬜ | |
| V08 | ⬜ | |
| V09 | ⬜ | |
| V10 | ⬜ | |
| V11 | ⬜ | |
| V12 | ⬜ | |
| V13 | ⬜ | |
| V14 | ⬜ | |
| V15 | ⬜ | |
| V16 | ⬜ | |
| V17 | ⬜ | |
| V18 | ⬜ | |
| V19 | ⬜ | |
| V20 | ⬜ | |
| V21 | ⬜ | |
| V22 | ⬜ | |
| V23 | ⬜ | |
| V24 | ⬜ | |
| V25 | ⬜ | |
| P10 | ⬜ | |
| V26 | ⬜ | |
| V27 | ⬜ | |
| V28 | ⬜ | |
| V29 | ⬜ | |