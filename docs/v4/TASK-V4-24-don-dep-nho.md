# TASK-V4-24 — Dọn dẹp: bỏ JWT khỏi body, bỏ email khỏi log, SSL bắt buộc, gỡ thư viện thừa, xoá file rác

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 (Dọn dẹp) |
| Phụ thuộc | V4-23 |
| Effort | M (5 commit nhỏ, mỗi phần 1 commit) |
| Xử lý | L1, L7, L9, L10, L11 |
| Skill | `security-review`, `csharp-testing`, `react-testing` |

## 1. Mục tiêu (kiểm được)
1. **L1**: `POST /auth/login`, `/auth/link-account`, `/auth/refresh` không còn trả JWT trong body (chỉ cookie `HttpOnly`). Lý do: nếu site dính XSS, script gọi `/auth/refresh` (cookie tự gửi) sẽ **đọc được** JWT trong body và mang đi dùng nơi khác.
2. **L7**: không log nào ghi địa chỉ email người dùng.
3. **L9**: chuỗi kết nối dạng URI mặc định `SslMode.Require` (trừ máy dev nội bộ).
4. **L10**: gỡ các gói npm không còn được import.
5. **L11**: xoá khỏi git các file rác ở gốc repo (danh sách bước 0), thêm `.gitignore` tương ứng.
6. Đăng nhập, làm mới phiên, đăng xuất trên web vẫn chạy (FE không đọc JWT trong body — đã kiểm: `grep -rn "\.jwt\b" frontend/src` không có).

## 2. Hiện trạng (đã xác minh 15/10)
- DTO: `backend/Application/DTOs/Auth/LoginResponse.cs` `LoginResponse(string Jwt, DateTime ExpiresAt, TravelerDto Traveler)`; `LinkAccountResponse(bool Success, string Jwt, TravelerDto Traveler)`; `RefreshTokenResponse(DateTime ExpiresAt, string? Token = null)` (AuthController ~dòng 250 trả `newJwt`).
- Test BE đọc JWT từ body để đặt header `Bearer`: `AdminVerifyEmailTests`, `AvatarTests`, `ChatLimitsTests`, `CheckinStampFlowTests`, `DollClaimTests`, `GamificationStatusTests`, `ProfileEndpointsTests`, `RequestsE2eMatrixTests` (tìm lại bằng `grep -rln "\.Jwt\b\|Bearer" backend/WebApi.IntegrationTests --include=*.cs`).
- Log có email: `AuthController.cs` dòng ~335, 338, 452, 468, 475, 493, 496, 538; `SmtpEmailService.cs` ~197, 203 (`{Email}`); có thể còn tên thuộc tính khác (`{UserEmail}`, `{To}`…).
- `Program.cs` `NormalizePostgresConnectionString` (~dòng 762–800): nhánh URI mặc định `SslMode.Prefer`, `?sslmode=disable|require` ghi đè; chuỗi dạng `key=value` trả nguyên.
- `frontend/package.json` — gói **không** thấy `import` nào trong `src`, `e2e`, `scripts`, file cấu hình: `@supabase/supabase-js`, `@microsoft/signalr`, `html2canvas`, `@types/html2canvas`, `jwt-decode`, `@react-oauth/google`.
- File rác đang được git theo dõi ở gốc: `chat_stream_q1_report.txt` … `chat_stream_q10_report.txt`, `chat_test_results.txt`, `list_pretty.txt`, `swagger.json`, `swagger2.json`, `test_api.json`, `v327_data.html`, `test-jwt.cs` (có JWT secret viết cứng — chủ dự án đã xác nhận khác production ở Đợt 0 mục 0.3), `.superpowers/sdd/workspace/kb-debug-last.txt`, `backend/obj/Api.EntityFrameworkCore.targets`. **Giữ** `data_export_vi.csv` (dữ liệu KB 140 dòng — chưa rõ còn dùng; hỏi).

## 3. Phạm vi file
Phần 1: 3 DTO, `AuthController.cs`, TẠO `backend/WebApi.IntegrationTests/Utils/AuthCookie.cs`, các test liệt kê, kiểu FE tương ứng nếu có (`grep -rn "jwt" frontend/src/lib/api.ts frontend/src/types.ts`).
Phần 2: `AuthController.cs`, `SmtpEmailService.cs`, chỗ khác tìm được.
Phần 3: `Program.cs` (+ test nếu có test cho hàm này).
Phần 4: `frontend/package.json`, `frontend/package-lock.json`.
Phần 5: các file rác, `.gitignore`.
Mọi phần: `docs/v4/PROGRESS.md`.

## 4. Các bước
0. **Bước 0 — báo cáo (DỪNG chờ duyệt)**: (a) với từng file rác: `git grep -n "<tên file>"` (ngoài chính nó) ⇒ có nơi tham chiếu thì ghi lại; (b) với từng gói npm: `grep -rn "<tên gói>" frontend --include=*.{ts,tsx,js,mjs,cjs,json} --exclude-dir=node_modules` (tính cả `import(` động, `next.config.ts`, `jest.config.js`); (c) danh sách log có email (file:dòng). Gửi bảng; chủ dự án duyệt danh sách xoá.
1. **L1**: bỏ trường `Jwt`/`Token` khỏi 3 DTO và chỗ tạo trong `AuthController` (giữ `ExpiresAt`, `Traveler`, `Success`). Test: tạo `AuthCookie.Jwt(HttpResponseMessage res)` đọc giá trị cookie `vitale_jwt` từ các header `Set-Cookie`; thay mọi `login.Jwt`/`body.jwt` trong test bằng hàm này (giữ cách đặt header `Bearer` như cũ). Không đổi hành vi test.
2. **L7**: bỏ email khỏi mọi câu log; thay bằng `AccountId`/`TravelerId` nếu có sẵn trong ngữ cảnh, không có thì bỏ hẳn tham số. Riêng "Password reset requested for non-existent email" ⇒ log không kèm gì.
3. **L9**: nhánh URI: mặc định `SslMode.Require`; nếu `host` là `localhost`, `127.0.0.1`, `::1` hoặc **không có dấu chấm** (tên container docker như `db`, `vitale_db`) ⇒ `SslMode.Prefer` như cũ; `?sslmode=` trong URI vẫn ghi đè. Chuỗi `key=value` giữ nguyên.
4. **L10**: `npm uninstall <các gói đã duyệt>` trong `frontend` (cập nhật cả lock file); `npm run build` + `npm test` phải PASS.
5. **L11**: `git rm` các file đã duyệt; `.gitignore` thêm `chat_stream_*_report.txt`, `chat_test_results.txt`, `swagger*.json`, `test_api.json`, `test-jwt.cs`, `**/obj/`, `**/bin/` (nếu chưa có), `.superpowers/sdd/workspace/`. Không viết lại lịch sử git (file cũ vẫn còn trong lịch sử — chấp nhận, repo private).

## 5. Test
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx` | PASS |
| `npm test` + `npm run build` (frontend) | PASS |
| `scripts/verify.ps1` | PASS |
| `grep -rn "{Email}" backend --include=*.cs \| grep -i "Log"` | Không còn |
| Integration: `POST /auth/login` ⇒ JSON không có khoá `jwt`/`token`, có `Set-Cookie: vitale_jwt` | Đúng |

## 6. Kiểm chứng
Sau deploy: đăng nhập web, F5, chờ 20 phút thao tác (làm mới phiên), đăng xuất — đều chạy.

## 7. Việc chủ dự án làm tay
Duyệt bảng Bước 0; trả lời có xoá `data_export_vi.csv` không. Deploy BE + FE.

## 8. Commit (5 commit)
1. `fix(security): V4-24 không trả JWT trong body, chỉ dùng cookie HttpOnly`
2. `fix(privacy): V4-24 bỏ địa chỉ email khỏi log`
3. `fix(security): V4-24 kết nối Postgres mặc định SSL bắt buộc`
4. `chore(deps): V4-24 gỡ thư viện frontend không dùng`
5. `chore: V4-24 xoá file rác khỏi git, cập nhật .gitignore`
