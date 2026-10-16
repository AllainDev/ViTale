# TASK-V4-02 — Sửa luồng đăng nhập Google/Facebook (chiếm tài khoản trước, cookie ngoài, không email, gắn nhầm traveler)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V4-01 |
| Effort | M |
| Xử lý | S1 (Cao), L3, N2, N3 |
| Skill | `security-review`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
1. **S1**: Ai đó đăng ký trước bằng email của nạn nhân (chưa xác minh). Khi nạn nhân đăng nhập Google/Facebook bằng email đó ⇒ mật khẩu của người đăng ký trước **mất hiệu lực**, mọi phiên cũ bị thu hồi, traveler cũ bị gỡ khỏi tài khoản.
2. **Google `email_verified = false`** ⇒ không gắn vào tài khoản có sẵn theo email; báo lỗi `email_unverified`.
3. **N2**: Facebook không trả email ⇒ **không tạo tài khoản**, chuyển về FE với `error=email_required` (đã chốt: chỉ thông báo).
4. **N3**: Đang đăng nhập tài khoản A rồi đăng nhập OAuth tài khoản B mới ⇒ traveler của A **không** bị chuyển sang B.
5. **L3**: Sau khi phát phiên ở `Callback`, cookie ngoài `.AspNetCore.Cookies` bị xoá; đăng xuất cũng xoá cookie này ⇒ gọi lại `/api/v1/auth/callback` sau đăng xuất **không** ra phiên mới.
6. `GET /api/v1/auth/login/{provider}` với provider lạ ⇒ chuyển về FE `error=auth_failed` (không 500).
7. FE `/auth/callback?error=…` hiện thông báo rõ (bộ thông báo của V4-03) thay vì lặng lẽ về trang chủ.

## 2. Hiện trạng (đã xác minh)
- `backend/WebApi/Controllers/AuthController.cs`:
  - `Login(string provider)` (~dòng 64–72): `Challenge(properties, provider)` với mọi chuỗi ⇒ provider lạ ném lỗi 500.
  - `Callback` (~dòng 83–183): đọc claims từ scheme Cookies; nếu chưa có tài khoản theo provider ⇒ tìm theo email ⇒ `existingEmailAccount.LinkOAuthProvider(provider, oAuthUserId)` khi `OAuthProvider == null`; nếu tài khoản đã có provider khác ⇒ cho vào luôn; không có ⇒ `PassportAccount.CreateWithOAuth(provider, oAuthUserId, email ?? "", name)`. Sau đó **luôn** `traveler.LinkAccount(account.Id)` (kể cả traveler không ẩn danh). Không `SignOutAsync` scheme Cookies.
  - `ClearAuthCookies` (~dòng 717–742): xoá `vitale_jwt`, `vitale_refresh_token`, `vitale_session`; **không** xoá `.AspNetCore.Cookies`.
- `backend/Domain/Entities/PassportAccount.cs` `LinkOAuthProvider` (~dòng 75–83): đặt provider, uid, `IsEmailVerified = true`, **giữ `PasswordHash`**.
- `Register` (~dòng 294–343) gắn traveler hiện tại vào tài khoản **trước khi** xác minh email.
- `backend/WebApi/Program.cs` (~dòng 514–545): `.AddCookie()` mặc định; `.AddGoogle(...)` chỉ map `name`; `.AddFacebook(...)` `Fields.Add("name")`. `OnRemoteFailure` ⇒ `/auth/callback?error=remote_failure`.
- Unique index `idx_passport_accounts_email` ⇒ người Facebook không email thứ hai ⇒ 500.
- `frontend/src/app/auth/callback/page.tsx`: có `error` ⇒ `router.push('/')` ngay.
- Thu hồi phiên: `Admin.AccountSessionRevoker.RevokeAllAsync(accountId, ct)`.

## 3. Phạm vi file
- `backend/WebApi/Controllers/AuthController.cs`
- `backend/Domain/Entities/PassportAccount.cs`
- `backend/WebApi/Program.cs` (chỉ khối `.AddGoogle`)
- TẠO `backend/Infrastructure/Services/OAuthSignInService.cs` (+ interface trong `Application/Interfaces/Services/IOAuthSignInService.cs`, đăng ký DI cạnh các service auth trong `Program.cs`)
- TẠO `backend/WebApi.IntegrationTests/OAuthSignInTests.cs`
- `frontend/src/app/auth/callback/page.tsx`, `frontend/src/lib/locales/en.ts`, `frontend/src/lib/locales/vi.ts`
- `docs/v4/PROGRESS.md`

## 4. Các bước
1. **Tách logic ra service để test được.** `OAuthSignInService.ResolveAsync(OAuthIdentity id, Traveler current, CancellationToken ct)` trả `(PassportAccount account, Traveler traveler)` hoặc ném `AppException` với mã:
   - `OAUTH_EMAIL_REQUIRED` (email rỗng/null), `OAUTH_EMAIL_UNVERIFIED` (`id.EmailVerified == false`).
   - `OAuthIdentity` = record `(OAuthProvider Provider, string ProviderUserId, string? Email, bool? EmailVerified, string? Name)`.
   - Thứ tự xử lý (giữ đúng):
     a. Có tài khoản theo `(provider, uid)` ⇒ dùng tài khoản đó (logic traveler như cũ: traveler hiện tại ẩn danh ⇒ chuyển dữ liệu sang traveler đã liên kết bằng `MigrateAnonymousDataAsync` hiện có — đưa hàm này vào service hoặc gọi lại từ controller, không viết lại logic).
     b. Email rỗng ⇒ `OAUTH_EMAIL_REQUIRED`. `EmailVerified == false` ⇒ `OAUTH_EMAIL_UNVERIFIED` (null = provider không gửi = coi như đã xác minh — Facebook).
     c. Có tài khoản theo email:
        - Tài khoản **chưa xác minh** (`!IsEmailVerified`) ⇒ gọi `account.ClaimByOAuth(provider, uid)` (bước 2) ⇒ `RevokeAllAsync(account.Id)` ⇒ gỡ liên kết mọi traveler đang trỏ vào tài khoản: `UPDATE travelers SET linked_account_id = NULL, is_anonymous = true WHERE linked_account_id = @accountId` (EF `ExecuteUpdateAsync`).
        - Tài khoản đã xác minh, `OAuthProvider == null` ⇒ `LinkOAuthProvider` như cũ.
        - Tài khoản đã có provider khác ⇒ cho vào như cũ.
     d. Không có ⇒ `CreateWithOAuth(provider, uid, email, name)`.
     e. Gắn traveler (trường hợp c, d): `current.IsAnonymous` ⇒ `current.LinkAccount(account.Id)`; **không** ẩn danh (đang thuộc tài khoản khác) ⇒ tạo traveler mới `Traveler.CreateAnonymous(...)` rồi `LinkAccount` (N3).
2. **Domain** `PassportAccount.ClaimByOAuth(OAuthProvider provider, string uid)`: chỉ cho phép khi `!IsEmailVerified`; đặt `PasswordHash = null`, `EmailVerificationToken = null`, `EmailVerificationTokenExpiresAt = null`, `PasswordResetToken = null`, `PasswordResetTokenExpiresAt = null`, rồi provider/uid/`IsEmailVerified = true`. `LinkOAuthProvider` giữ nguyên.
3. **Program.cs** `.AddGoogle`: thêm `options.ClaimActions.MapJsonKey("email_verified", "email_verified");`. Trong `Callback` đọc claim `email_verified` (`"true"`/`"false"`, không có ⇒ null).
4. **Callback**: đọc claims như cũ ⇒ `ResolveAsync` ⇒ phát phiên như cũ ⇒ **`await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);`** ⇒ redirect `?status=success`. Bắt `AppException` mã `OAUTH_EMAIL_REQUIRED` / `OAUTH_EMAIL_UNVERIFIED` ⇒ cũng `SignOutAsync` ⇒ redirect `{frontendUrl}/auth/callback?error=email_required` / `error=email_unverified`.
5. **Login(provider)**: chỉ nhận (không phân biệt hoa thường) `Google`, `Facebook` ⇒ chuẩn hoá đúng tên scheme; khác ⇒ `Redirect({frontendUrl}/auth/callback?error=auth_failed)`.
6. **ClearAuthCookies**: thêm `Response.Cookies.Delete(".AspNetCore.Cookies", new CookieOptions { Path = "/" });`.
7. **FE `app/auth/callback/page.tsx`**: có `error` ⇒ **không** tự chuyển trang; hiện khung thông báo theo mã (`access_denied`, `auth_failed`, `remote_failure`, `no_claims`, `missing_id`, `email_required`, `email_unverified`; mã lạ ⇒ câu chung) + nút "Quay lại đăng nhập" (`pathFor(lang, 'auth')`). Chuỗi EN/VI thêm vào `t.authMsg.oauthErrors.<mã>` trong 2 file locale. Câu `email_required`: EN "Your Facebook account didn't share an email address. Allow email access, or sign in with Google or email." · VI "Tài khoản Facebook của bạn không chia sẻ email. Hãy cho phép chia sẻ email, hoặc đăng nhập bằng Google / email." Câu `email_unverified`: EN "Your Google email isn't verified yet. Verify it with Google, or sign up with email." · VI "Email Google của bạn chưa được xác minh. Hãy xác minh với Google, hoặc đăng ký bằng email."
   (V4-03 sẽ gom mọi thông báo lỗi đăng nhập về 1 hàm; task này chỉ cần các chuỗi trên tồn tại.)

## 5. Test (integration, `OAuthSignInTests.cs`, gọi thẳng `IOAuthSignInService` từ `_factory.Services`)
1. **S1**: tạo tài khoản email X chưa xác minh có mật khẩu + 1 traveler liên kết + 1 refresh token ⇒ `ResolveAsync(Google, uid, X, true)` với traveler ẩn danh mới ⇒ `PasswordHash == null`, `IsEmailVerified == true`, refresh token cũ bị thu hồi, traveler cũ có `LinkedAccountId == null`, traveler mới liên kết tài khoản. Gọi `POST /api/v1/auth/login` mật khẩu cũ ⇒ 401.
2. Tài khoản email X đã xác minh, chưa provider ⇒ giữ `PasswordHash`.
3. `EmailVerified == false` ⇒ `OAUTH_EMAIL_UNVERIFIED`, DB không đổi.
4. Email null ⇒ `OAUTH_EMAIL_REQUIRED`, không tạo tài khoản.
5. **N3**: traveler hiện tại đã liên kết tài khoản A ⇒ OAuth tài khoản mới B ⇒ traveler của A vẫn trỏ A; B có traveler mới.
6. `GET /api/v1/auth/login/abc` ⇒ 302 tới `/auth/callback?error=auth_failed`.
7. Jest `app/auth/callback`: `?error=email_required` ⇒ hiện đúng câu, không gọi `router.push('/')`.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~OAuthSignIn"` | PASS |
| `scripts/verify.ps1` | PASS |
| Tay trên production sau deploy: đăng nhập Google, Facebook; đăng xuất rồi mở `https://api.vitale.com.vn/api/v1/auth/callback` | Đăng nhập bình thường; mở callback sau đăng xuất ⇒ `error=auth_failed`, không vào được |

## 7. Việc chủ dự án làm tay
Deploy BE + FE; thử tay dòng cuối bảng 6.

## 8. Commit
`fix(auth): V4-02 chặn chiếm tài khoản qua OAuth, bắt email Google đã xác minh, xoá cookie ngoài, không gắn nhầm traveler`
