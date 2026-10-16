# TASK-V4-26 — Lưu token xác minh email / đặt lại mật khẩu dạng băm (SHA-256)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 (Dọn dẹp) |
| Phụ thuộc | V4-01 (reset mật khẩu thu hồi phiên), V4-02 (`ClaimByOAuth` xoá token), V4-13 (chữ ký hàm thư) |
| Effort | M (1 migration) |
| Xử lý | L6 |
| Skill | `security-review`, `csharp-testing`, `postgres-patterns` |

## 1. Mục tiêu (kiểm được)
1. Cột `email_verification_token`, `password_reset_token` chỉ chứa **SHA-256 hex (64 ký tự, chữ thường)** của token; token gốc chỉ nằm trong email gửi đi. Lộ bản sao DB không dùng được link.
2. Link đã gửi **trước** khi deploy vẫn dùng được (migration băm luôn token cũ đang chờ).
3. Hạn dùng giữ nguyên: xác minh 24 giờ, đặt lại 2 giờ, admin mời 72 giờ.
4. Mọi luồng chạy như cũ: đăng ký ⇒ xác minh; quên mật khẩu ⇒ đặt lại; gửi lại xác minh; admin tạo người dùng + gửi lời mời; admin gửi link đặt lại / xác minh; admin đổi email.

## 2. Hiện trạng (đã xác minh 15/10)
- `backend/Domain/Entities/PassportAccount.cs`: `GenerateEmailVerificationToken()` (~dòng 85, `Guid.NewGuid().ToString("N")`, +24 giờ), kiểm `EmailVerificationToken != token` (~96); `GeneratePasswordResetToken()` (~117, +2 giờ), kiểm (~125); `CreateByAdmin` tự gán `PasswordResetToken` (+72 giờ, ~250); `ChangeEmailByAdmin` gọi `GenerateEmailVerificationToken()`; `Anonymize` xoá token.
- Nơi đọc token gốc để gửi thư: `AuthController` ~329 (Register), ~487 (ForgotPassword), ~562 (ResendVerification); `Admin/UsersController` ~144 (Create + SendInvite), ~173 (đổi email), ~261 (gửi lại xác minh), ~273 (SendReset). Tìm thêm: `grep -rn "PasswordResetToken\|EmailVerificationToken" backend --include=*.cs` (bỏ `Migrations`, `obj`).
- Tra cứu: `PassportAccountRepository.GetByEmailVerificationTokenAsync` (~33), `GetByPasswordResetTokenAsync` (~39) so `==`; `AuthController` ~437, ~508, ~523.
- Chỉ mục: `ApplicationDbContext` ~118–121 trên 2 cột. Độ dài cột: kiểm `HasMaxLength` của 2 cột trong `ApplicationDbContext` và snapshot migration — nếu < 64 thì migration phải nới.

## 3. Phạm vi file
TẠO `backend/Domain/Common/TokenHash.cs`; `PassportAccount.cs`; `PassportAccountRepository.cs`; `AuthController.cs`; `Admin/UsersController.cs`; `ApplicationDbContext.cs` (chỉ nếu phải nới độ dài); migration `HashAccountTokens`; test liên quan + TẠO `backend/WebApi.IntegrationTests/TokenHashTests.cs`; `docs/v4/PROGRESS.md`.

## 4. Các bước
1. `TokenHash.Sha256Hex(string raw)` = `Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant()`.
2. `PassportAccount`:
   - `GenerateEmailVerificationToken()` và `GeneratePasswordResetToken()` **trả về** `string` token gốc (32 ký tự hex từ `RandomNumberGenerator.GetHexString(32, lowercase: true)`), lưu `TokenHash.Sha256Hex(raw)`.
   - Hàm kiểm token: so `TokenHash.Sha256Hex(token)` với giá trị lưu bằng `CryptographicOperations.FixedTimeEquals` (byte UTF-8).
   - `CreateByAdmin(string email, string? fullName, out string rawResetToken)`.
   - `ChangeEmailByAdmin(string newEmail)` ⇒ trả `string` token xác minh gốc.
3. Nơi gửi thư: dùng giá trị trả về thay cho đọc thuộc tính (`var raw = account.GenerateEmailVerificationToken(); … SendEmailVerificationAsync(…, raw, …)`). Không còn chỗ nào đọc thuộc tính token để gửi thư (kiểm bằng grep).
4. Repository: `GetBy…TokenAsync(string token)` ⇒ `var h = TokenHash.Sha256Hex(token); … a.EmailVerificationToken == h`.
5. Migration `HashAccountTokens` (nới cột lên `varchar(64)` trước nếu cần):
   ```sql
   UPDATE passport_accounts SET email_verification_token = encode(sha256(convert_to(email_verification_token, 'UTF8')), 'hex')
   WHERE email_verification_token IS NOT NULL AND length(email_verification_token) <> 64;
   UPDATE passport_accounts SET password_reset_token = encode(sha256(convert_to(password_reset_token, 'UTF8')), 'hex')
   WHERE password_reset_token IS NOT NULL AND length(password_reset_token) <> 64;
   ```
   (Token cũ là 32 ký tự ⇒ điều kiện `<> 64` tránh băm 2 lần nếu chạy lại.) `Down`: không làm gì (không đảo được băm — ghi chú).

## 5. Test (`TokenHashTests.cs` + sửa test cũ nếu đọc thuộc tính token)
1. Đăng ký ⇒ giá trị cột `email_verification_token` dài 64, **khác** token trong thư (bản giả `IEmailService` bắt token) ⇒ gọi endpoint xác minh hiện có (đọc `AuthController` ~dòng 430 để lấy đúng method/đường dẫn) với token trong thư ⇒ thành công.
2. Quên mật khẩu ⇒ token trong thư đặt lại được; dùng lại lần 2 ⇒ `AUTH_TOKEN_INVALID`.
3. Token sai 1 ký tự ⇒ `AUTH_TOKEN_INVALID`.
4. Migration: chèn tay 1 tài khoản có token cũ 32 ký tự (`WithDbAsync` + SQL), chạy câu `UPDATE` của migration ⇒ link với token cũ vẫn xác minh được.
5. Admin tạo người dùng + gửi lời mời ⇒ token trong thư đặt mật khẩu được (hạn 72 giờ).
6. Toàn bộ test `AuthFlowTests`, `UserAdminTests`, `AdminVerifyEmailTests`, `PasswordUpgradeTests` PASS.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
Nhánh Neon sao lưu ⇒ migration `HashAccountTokens` ⇒ deploy BE **ngay sau** migration (giữa 2 bước này link mới phát ra từ bản cũ sẽ hỏng — làm liền tay, giờ ít người). Thử: đăng ký tài khoản thử ⇒ bấm link xác minh; quên mật khẩu ⇒ đặt lại.

## 8. Commit
`fix(security): V4-26 lưu token xác minh và đặt lại mật khẩu dạng SHA-256`
