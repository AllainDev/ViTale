# TASK-V4-23 — Hiệu năng: tra traveler 1 lần/request (async), tìm tài khoản theo email dùng được chỉ mục

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 (Dọn dẹp) |
| Phụ thuộc | V4-06 (BaseController đã sửa), V4-02 (OAuth) |
| Effort | M (1 migration dữ liệu) |
| Xử lý | P3 |
| Skill | `backend-patterns`, `postgres-patterns`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
1. Request có JWT: traveler được đọc từ DB **đúng 1 lần**, bằng `await` (không `.GetAwaiter().GetResult()` ở đường JWT).
2. `PassportAccountRepository.GetByEmailAsync` so sánh `a.Email == normalized` (dùng chỉ mục unique `idx_passport_accounts_email`), không còn `a.Email.ToLower()`.
3. Mọi email lưu vào `passport_accounts.email` đều `Trim().ToLowerInvariant()` (kể cả tạo bằng OAuth); dữ liệu cũ được chuyển về chữ thường bằng migration.

## 2. Hiện trạng (đã xác minh)
- `backend/WebApi/Controllers/BaseController.cs`: `CurrentTraveler` (dòng ~11–40) có claim `tid` ⇒ `repo.GetByIdAsync(travelerId).GetAwaiter().GetResult()` **mỗi lần** truy cập thuộc tính (1 action gọi nhiều lần ⇒ nhiều truy vấn); `GetCurrentTravelerAsync()` = `Task.FromResult(CurrentTraveler)`. Sau V4-06 có thêm nhánh tạo traveler ẩn danh lười (vẫn sync — giữ).
- `Program.cs`: thứ tự `AnonymousIdentityMiddleware` ⇒ `UseAuthentication` ⇒ `UseRateLimiter` ⇒ … (xem ~dòng 700–736 sau các task trước).
- `backend/Infrastructure/Repositories/PassportAccountRepository.cs:26–31`: `email.ToLowerInvariant()` rồi `a.Email.ToLower() == normalizedEmail` ⇒ Postgres không dùng chỉ mục unique trên `email`.
- `PassportAccount.CreateWithOAuth` (dòng ~42–54) lưu `Email = email` nguyên dạng; `CreateWithEmailPassword` lưu `email.ToLowerInvariant()` (không `Trim`); `ChangeEmailByAdmin`, `CreateByAdmin` đã `Trim().ToLowerInvariant()`.
- Nơi khác so `Email ==` trực tiếp (`UsersController` 132/166/394/402, `MeController` 129, `QrTokenAdminService` 264) — đúng khi dữ liệu đã chữ thường.

## 3. Phạm vi file
TẠO `backend/WebApi/Middleware/CurrentTravelerMiddleware.cs`; `Program.cs` (1 dòng `UseMiddleware`); `BaseController.cs`; `PassportAccount.cs`; `PassportAccountRepository.cs`; migration `NormalizeAccountEmails` (chỉ SQL dữ liệu); TẠO `backend/WebApi.IntegrationTests/CurrentTravelerTests.cs`; `docs/v4/PROGRESS.md`.

## 4. Các bước
1. **`CurrentTravelerMiddleware`** (đặt **ngay sau** `UseRateLimiter()` ⇒ request bị 429 không tốn truy vấn): nếu `ctx.User` có claim `tid` hợp lệ ⇒ `await repo.GetByIdAsync(id, ctx.RequestAborted)` ⇒ có ⇒ `ctx.Items["CurrentTraveler"] = traveler` (ghi đè giá trị cookie ẩn danh nếu có); không có ⇒ `ctx.Items["CurrentTravelerMissing"] = true`. Không có claim ⇒ không làm gì.
2. **`BaseController.CurrentTraveler`**: (a) có claim `tid` ⇒ trả `Items["CurrentTraveler"]` nếu là traveler có `Id == tid`, ngược lại `UnauthorizedException` (không truy vấn lại); (b), (c), (d) giữ đúng như V4-06. `GetCurrentTravelerAsync()` giữ chữ ký.
3. Kiểm: `grep -rn "GetAwaiter().GetResult()" backend/WebApi` — chỉ còn ở nhánh tạo traveler ẩn danh của V4-06 (ghi chú `// ponytail: sync, chỉ chạy 1 lần cho khách mới; chuyển async khi đổi mọi chỗ gọi CurrentTraveler`).
4. **Email**: `CreateWithOAuth` và `CreateWithEmailPassword` ⇒ `(email ?? "").Trim().ToLowerInvariant()`. `GetByEmailAsync` ⇒ `var e = email.Trim().ToLowerInvariant(); … a.Email == e`. Tìm thêm mọi chỗ gán/so email tài khoản người dùng bằng `ToLower()` trong `backend/WebApi`, `backend/Infrastructure`, `backend/Application` (trừ ô tìm kiếm admin `Contains`) và sửa cùng cách.
5. **Migration** `NormalizeAccountEmails`: `Up` = `migrationBuilder.Sql("UPDATE passport_accounts SET email = lower(trim(email)) WHERE email <> lower(trim(email));")`; `Down` = không làm gì (ghi chú: không khôi phục được hoa/thường cũ). Nếu dữ liệu có 2 email chỉ khác hoa/thường ⇒ câu `UPDATE` vi phạm unique ⇒ migration lỗi và **không** đổi gì (transaction) ⇒ đúng ý (chủ dự án kiểm trước, mục 7).

## 5. Test (`CurrentTravelerTests.cs`)
1. Đếm truy vấn: bật `DbCommandInterceptor` đếm câu `SELECT … FROM travelers WHERE id` trong 1 request `GET /api/v1/auth/profile` (JWT) ⇒ đúng **1**.
2. JWT của traveler đã xoá ⇒ 401.
3. JWT hợp lệ + cookie `vitale_session` của traveler ẩn danh khác ⇒ endpoint dùng traveler của JWT.
4. Không JWT, có cookie ẩn danh ⇒ như V4-06.
5. Đăng ký `" Foo@Bar.com "` ⇒ lưu `foo@bar.com`; đăng nhập `FOO@bar.com` ⇒ thành công.
6. Tạo tài khoản OAuth (giả claim email `Mixed@Case.com`) ⇒ lưu chữ thường.
7. Toàn bộ test hiện có PASS.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
1. **Trước khi chạy migration** trên Neon: `select lower(trim(email)) e, count(*) from passport_accounts group by 1 having count(*) > 1;` ⇒ phải **0 dòng**. Có dòng ⇒ DỪNG, gửi agent số dòng (không gửi email) để bàn cách gộp.
2. Nhánh Neon sao lưu ⇒ migration ⇒ deploy BE.

## 8. Commit
`perf(api): V4-23 đọc traveler 1 lần/request bằng async, email tài khoản chuẩn hoá chữ thường dùng chỉ mục`
