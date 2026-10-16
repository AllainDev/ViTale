# TASK-V4-13 — Chống lạm dụng email: bỏ tên người nhập khỏi thư, tối đa 3 thư/địa chỉ nhận/24 giờ

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V4-10 (`MaintenanceCleanupService` không còn là hosted service) |
| Effort | M (1 migration) |
| Xử lý | S9 (chưa Turnstile — quyết định Q7) |
| Skill | `security-review`, `csharp-testing`, `postgres-patterns` |

## 1. Mục tiêu (kiểm được)
1. Kẻ xấu nhập email của người khác + "tên" là câu quảng cáo/lừa đảo ⇒ thư ViTale gửi đi **không chứa** chuỗi đó. Áp cho 4 mẫu thư khách: Verification, PasswordReset, Welcome, RequestReceived (EN + VI). Lời chào thành "Hi," / "Xin chào," và "Thank you!" / "Cảm ơn bạn!".
2. Một địa chỉ email nhận tối đa **3 thư/24 giờ** (cửa sổ trượt) từ 3 nguồn khách tự kích: đăng ký (`/auth/register`), gửi lại xác minh (`/auth/resend-verification`), xác nhận phiếu (`/requests`). Vượt ⇒ **không gửi**, phản hồi HTTP **giữ nguyên như khi gửi thành công** (không lộ gì).
3. Thư do nhân viên kích ở trang admin (`UsersController`) và thư báo phiếu mới cho nhân viên (`RequestStaffNotify`, giữ tên khách) **không** bị đếm/không đổi.
4. Không lưu email dạng rõ cho việc đếm: lưu SHA-256 của email đã `Trim().ToLowerInvariant()`.

## 2. Hiện trạng (đã xác minh)
- Mẫu thư `backend/Infrastructure/Templates/Emails/`: `{{FullName}}` ở `Verification.{en,vi}.html`, `PasswordReset.{en,vi}.html`, `Welcome.{en,vi}.html` (dòng 19); `{{Name}}` ở `RequestReceived.{en,vi}.html` (dòng 10) và `RequestStaffNotify.html` (giữ).
- `backend/Infrastructure/Services/SmtpEmailService.cs`: `SendEmailVerificationAsync(toEmail, fullName, token, language)`, `SendPasswordResetAsync(toEmail, fullName, …)`, `SendWelcomeEmailAsync(toEmail, fullName, …)`, `SendRequestReceivedAsync(toEmail, name, code, language, type, contactChannel)` — thay `{{FullName}}`/`{{Name}}` (đã HtmlEncode). Interface `backend/Application/Interfaces/Services/IEmailService.cs`.
- Nơi gọi: `AuthController` dòng ~326 (Register), ~450 (Welcome), ~484 (ForgotPassword), ~559 (ResendVerification — **tạo token mới trước rồi mới gửi**); `Admin/UsersController` ~144, 173, 261, 273; `RequestsController` ~114 (khách) và ~117 (nhân viên). Bản giả `IEmailService` trong test: `RequestsTests.cs`, `RequestsE2eMatrixTests.cs`, `UserAdminTests.cs`.
- Giới hạn IP hiện có (`Program.cs` ~dòng 344–351): `/requests` 5/600 s, `/auth/register` 10/600 s, `/auth/resend-verification` 5/600 s — kẻ xấu đổi IP là qua.

## 3. Phạm vi file
4 cặp mẫu thư khách (8 file `.html`), `IEmailService.cs`, `SmtpEmailService.cs`, `AuthController.cs`, `Admin/UsersController.cs` (chỉ bỏ đối số tên), `RequestsController.cs`, TẠO `backend/Domain/Entities/EmailSendLog.cs`, `ApplicationDbContext.cs`, migration `AddEmailSendLog`, TẠO `backend/Infrastructure/Services/EmailRecipientThrottle.cs` (+ đăng ký DI), `MaintenanceCleanupService.cs` (dọn), các bản giả `IEmailService` trong test, TẠO `backend/WebApi.IntegrationTests/EmailThrottleTests.cs`, `docs/v4/PROGRESS.md`.

## 4. Các bước
1. **Mẫu thư**: `Hi <strong>{{FullName}}</strong>,` ⇒ `Hi,`; `Xin chào <strong>{{FullName}}</strong>,` ⇒ `Xin chào,`; `Thank you, {{Name}}!` ⇒ `Thank you!`; `Cảm ơn {{Name}}!` ⇒ `Cảm ơn bạn!`. Không sửa chỗ khác trong mẫu. `RequestStaffNotify.html` giữ nguyên.
2. **Interface + SmtpEmailService**: bỏ tham số `fullName` khỏi `SendEmailVerificationAsync`, `SendPasswordResetAsync`, `SendWelcomeEmailAsync`; bỏ `name` khỏi `SendRequestReceivedAsync`; xoá các `.Replace("{{FullName}}"…)`/`.Replace("{{Name}}"…)` tương ứng. Sửa mọi nơi gọi + bản giả trong test (chỉ bỏ đối số).
3. **Bảng** `email_send_log`: entity `EmailSendLog { long Id; string RecipientHash; DateTime SentAt; }`, cột `id bigserial pk`, `recipient_hash varchar(64) not null`, `sent_at timestamptz not null`, index `(recipient_hash, sent_at)`. Migration chỉ tạo bảng này (kiểm file migration).
4. **`EmailRecipientThrottle`** (scoped, dùng `ApplicationDbContext`): `Task<bool> TryAcquireAsync(string email, CancellationToken ct)`:
   ```sql
   INSERT INTO email_send_log (recipient_hash, sent_at)
   SELECT {hash}, now()
   WHERE (SELECT count(*) FROM email_send_log WHERE recipient_hash = {hash} AND sent_at > now() - interval '24 hours') < {limit}
   RETURNING id
   ```
   Có dòng ⇒ `true`. `limit` = cấu hình `EMAIL_PER_RECIPIENT_DAILY` (mặc định 3). Chú thích `// ponytail: 2 request cùng lúc có thể cùng lọt (tối đa limit+1); 1 máy Cloud Run nên chấp nhận.`
5. **Gắn vào 3 nơi** (đặt **trước** việc tạo token/gửi):
   - `Register`: `if (await throttle.TryAcquireAsync(request.Email, ct)) { gửi như cũ } else _logger.LogWarning("Verification email throttled")` (không ghi email vào log). Tài khoản vẫn được tạo, phản hồi giữ nguyên.
   - `ResendVerification`: sau khi xác định `account != null && !IsEmailVerified`: `if (!await throttle.TryAcquireAsync(account.Email, ct)) return Ok(<cùng body như nhánh thành công>);` **trước** `GenerateEmailVerificationToken()` (không làm hỏng link đã gửi).
   - `RequestsController` bước 7: thư khách chỉ gửi khi `TryAcquireAsync(request.Email)`; bị chặn ⇒ ghi `CustomerRequestEvent` `"email", …, "confirmation throttled"`; **vẫn** gửi thư cho nhân viên. Phiếu vẫn lưu, phản hồi giữ nguyên.
   - `Welcome` (sau xác minh) và `ForgotPassword`: **không** đếm (thư tới tài khoản đã có; ghi FINDINGS câu hỏi "có đếm ForgotPassword không").
6. **Dọn**: `MaintenanceCleanupService.RunOnceAsync` thêm `DELETE FROM email_send_log WHERE sent_at < now() - interval '2 days'` (đếm vào log như các bước khác).
7. `.env.example`: `EMAIL_PER_RECIPIENT_DAILY=3` + chú thích.

## 5. Test (`EmailThrottleTests.cs`, bản giả `IEmailService` đếm số thư theo địa chỉ, như `RequestsTests`)
1. 4 lần `POST /api/v1/requests` cùng email nhận (đổi IP giả bằng header `X-Forwarded-For` nếu cần vượt giới hạn IP — làm như test hiện có) ⇒ cả 4 đều 2xx, phiếu được lưu 4, thư khách chỉ 3, thư nhân viên 4.
2. Đăng ký + 3 lần resend cùng email ⇒ tổng thư xác minh = 3; lần bị chặn **không** đổi `email_verification_token` trong DB.
3. Email khác chữ hoa/thường + khoảng trắng (`" A@x.com"` vs `"a@x.com"`) đếm chung.
4. Bản ghi `sent_at` lùi 25 giờ ⇒ được gửi tiếp.
5. Nội dung thư (render thật `SmtpEmailService` qua phương thức dựng body nếu tách được; nếu không, đọc file mẫu) không còn `{{FullName}}`/`{{Name}}` ở 8 mẫu khách; `RequestStaffNotify.html` vẫn còn `{{Name}}`.
6. Chạy lại `RequestsTests`, `RequestsE2eMatrixTests`, `UserAdminTests`, `AuthFlowTests`.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~EmailThrottle\|FullyQualifiedName~Requests\|FullyQualifiedName~UserAdmin\|FullyQualifiedName~AuthFlow"` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
Neon tạo nhánh sao lưu ⇒ chạy migration `AddEmailSendLog` ⇒ deploy BE ⇒ (tuỳ chọn) đặt `EMAIL_PER_RECIPIENT_DAILY=3` trên Cloud Run. Thử: gửi 1 phiếu liên hệ bằng email của bạn ⇒ thư xác nhận không còn tên.

## 8. Commit
`fix(security): V4-13 thư gửi khách không chứa tên tự nhập, tối đa 3 thư/địa chỉ/24 giờ`
