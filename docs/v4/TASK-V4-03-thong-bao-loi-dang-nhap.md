# TASK-V4-03 — Thông báo lỗi đăng nhập/đăng ký rõ ràng, song ngữ + nút gửi lại email xác minh

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V4-02 (dùng lại chuỗi lỗi OAuth) |
| Effort | M |
| Xử lý | N4, N5 |
| Skill | `react-testing`, `frontend-a11y` |

## 1. Mục tiêu (kiểm được)
Quy tắc chủ dự án (14/10): **lỗi do người dùng ⇒ nói rõ cần làm gì; lỗi phía server/dev ⇒ một câu chung, không lộ chi tiết.** Luồng đăng nhập/đăng ký giữ nguyên, chỉ đổi thông báo.
1. Mọi màn đăng nhập/đăng ký/quên/đặt lại mật khẩu/xác minh email/đổi mật khẩu/callback OAuth hiện đúng câu theo `errorCode`, bằng **ngôn ngữ trang** (EN hoặc VI, không trộn).
2. Tài khoản chưa xác minh đăng nhập ⇒ câu "Hãy xác minh email" + nút **Gửi lại email xác minh**.
3. Mật khẩu chưa đủ mạnh ⇒ hiện danh sách điều kiện còn thiếu **trước khi gửi**, bằng ngôn ngữ trang.
4. 5xx / mã lạ / `INTERNAL_ERROR` / `AI_SERVICE_UNAVAILABLE` ⇒ "Something went wrong on our side. Please try again later." / "Hệ thống đang bận, vui lòng thử lại sau." — không hiện `message` của server.

## 2. Hiện trạng (đã xác minh)
- Backend trả lỗi dạng `{ errorCode, message, traceId, timestamp, details }` (`ExceptionHandlingMiddleware.WriteErrorAsync`); rate limiter trả `{ error, errorCode: "RATE_LIMIT_EXCEEDED", retryAfterSeconds }` (`Program.cs` ~dòng 290). Validate model trả `VALIDATION_ERROR` với `details.fields` (`InvalidModelStateResponseFactory`, `Program.cs` ~dòng 414).
- `frontend/src/components/auth/AuthScreen.tsx`: `extractCode` đọc `data.code` (**sai**, phải là `errorCode`); `mapAuthCode` chỉ có tiếng Việt và trả null với EN; fallback `data.error` (không tồn tại) ⇒ gần như luôn hiện `t.auth.loginError` / `t.auth.registerError`. Lỗi validate hiện chuỗi tiếng Anh thô của server (`firstField`).
- `frontend/src/app/auth/forgot-password/page.tsx`, `reset-password/page.tsx`: hiện `data.error || …` (trường không tồn tại).
- `frontend/src/app/auth/verify-email/page.tsx`: tự xử lý lỗi riêng.
- `frontend/src/components/auth/ProfileScreen.tsx`: `mapAuthCode` riêng (chỉ VI) cho đổi mật khẩu.
- `frontend/src/app/auth/callback/page.tsx`: V4-02 đã thêm hiện lỗi OAuth.
- Không có UI gửi lại email xác minh cho khách (endpoint `POST /api/v1/auth/resend-verification` có sẵn, body `{ email }`, luôn trả 200).
- `backend/WebApi/Controllers/AuthController.cs` `Register`: 2 lỗi email dùng chung `VALIDATION_ERROR` với `message` tiếng Anh.
- Chính sách mật khẩu: `backend/WebApi/Validators/PasswordRules.cs` — ≥ 10, ≤ 128 ký tự, có số, chữ hoa, chữ thường, ký tự đặc biệt trong `!@#$%^&*()_+-=[]{}|;:',.<>?/\`~\\"`, cho phép dấu cách.

## 3. Phạm vi file
- TẠO `frontend/src/lib/authErrors.ts` (+ `frontend/src/lib/__tests__/authErrors.test.ts`)
- TẠO `frontend/src/lib/passwordPolicy.ts` (+ test)
- `frontend/src/components/auth/AuthScreen.tsx`, `frontend/src/components/auth/ProfileScreen.tsx`
- `frontend/src/app/auth/forgot-password/page.tsx`, `reset-password/page.tsx`, `verify-email/page.tsx`, `callback/page.tsx`
- `frontend/src/lib/locales/en.ts`, `frontend/src/lib/locales/vi.ts`
- `backend/WebApi/Controllers/AuthController.cs` (chỉ 2 dòng `throw` email trong `Register`)
- test liên quan; `docs/v4/PROGRESS.md`

## 4. Các bước
1. **`lib/authErrors.ts`**: `export function authErrorMessage(status: number, data: unknown, lang: 'en'|'vi'): string` + `export function authErrorCode(data): string | undefined` (đọc `errorCode`, dự phòng `code`). Bảng mã ⇒ khoá locale `t.authErrors.<MÃ>`:

   | Mã | EN | VI |
   |---|---|---|
   | `AUTH_INVALID_CREDENTIALS` | Incorrect email or password. | Email hoặc mật khẩu không đúng. |
   | `AUTH_EMAIL_NOT_VERIFIED` | Please verify your email first. We can send the link again. | Bạn cần xác minh email trước. Có thể gửi lại link xác minh. |
   | `AUTH_ACCOUNT_LOCKED` | This account is locked. Please contact us. | Tài khoản đang bị khoá. Vui lòng liên hệ ViTale. |
   | `AUTH_EMAIL_TAKEN` | This email already has an account. Sign in or reset your password. | Email này đã có tài khoản. Hãy đăng nhập hoặc đặt lại mật khẩu. |
   | `AUTH_EMAIL_INVALID` | Please enter a valid email (temporary emails aren't accepted). | Email không hợp lệ (không nhận email tạm thời). |
   | `AUTH_EMAIL_DOMAIN_INVALID` | This email domain doesn't exist. Check for typos. | Tên miền email không tồn tại. Kiểm tra lại chính tả. |
   | `AUTH_TOKEN_INVALID` | This link is invalid or has expired. Please request a new one. | Link không hợp lệ hoặc đã hết hạn. Hãy yêu cầu link mới. |
   | `AUTH_SOCIAL_ONLY` | This account uses Google/Facebook sign-in. Use "Forgot password" to set a password. | Tài khoản này đăng nhập bằng Google/Facebook. Dùng "Quên mật khẩu" để đặt mật khẩu. |
   | `RATE_LIMIT_EXCEEDED` | Too many attempts. Please wait {seconds} seconds. | Thử quá nhiều lần. Vui lòng đợi {seconds} giây. (`seconds` lấy từ `retryAfterSeconds` hoặc `details.retryAfterSeconds`, thiếu ⇒ 60) |
   | `VALIDATION_ERROR` | theo trường (bước 3) | theo trường |
   | mất mạng (fetch ném) | Can't connect. Check your internet and try again. | Không kết nối được. Kiểm tra mạng rồi thử lại. |
   | status ≥ 500, mã lạ | câu chung mục 1.4 | câu chung mục 1.4 |

   OAuth (`email_required`, `email_unverified`, `access_denied`, `auth_failed`, `remote_failure`, `no_claims`, `missing_id`): dùng chuỗi V4-02 đã thêm (`access_denied` ⇒ "You cancelled the sign-in." / "Bạn đã huỷ đăng nhập."; các mã còn lại ngoài 2 mã email ⇒ "Sign-in with Google/Facebook failed. Please try again." / "Đăng nhập bằng Google/Facebook không thành công. Vui lòng thử lại.").
2. **`lib/passwordPolicy.ts`**: `checkPassword(pw): Array<'min'|'max'|'digit'|'upper'|'lower'|'special'>` đúng y `PasswordRules.cs` (cùng danh sách ký tự đặc biệt; `char.IsUpper/IsLower/IsDigit` ⇒ dùng regex Unicode `\p{Lu}`, `\p{Ll}`, `\p{Nd}` với cờ `u`). Chuỗi locale `t.passwordRules.<key>` EN/VI ("At least 10 characters" / "Ít nhất 10 ký tự", …).
3. **Lỗi `VALIDATION_ERROR` từ server**: với mỗi tên trường trong `details.fields` (`email`, `password`, `fullName`, `newPassword`, `token`) ⇒ câu theo trường: email ⇒ `AUTH_EMAIL_INVALID`; password/newPassword ⇒ "Password doesn't meet the requirements below." / "Mật khẩu chưa đạt các yêu cầu bên dưới." + hiện danh sách `checkPassword`; fullName ⇒ "Please enter your name (2–100 characters)." / "Vui lòng nhập họ tên (2–100 ký tự)."; khác ⇒ "Some details aren't valid. Please check and try again." / "Thông tin chưa hợp lệ, vui lòng kiểm tra lại." **Không** hiện chuỗi tiếng Anh thô của server.
4. **AuthScreen**: dùng `authErrorMessage`; xoá `mapAuthCode`, `extractCode`. Chế độ đăng ký: dưới ô mật khẩu hiện danh sách điều kiện (đánh dấu ✓ khi đạt) và khoá nút Đăng ký khi còn thiếu. Khi lỗi `AUTH_EMAIL_NOT_VERIFIED`: hiện nút **Gửi lại email xác minh** ⇒ `POST {API_BASE_URL}/auth/resend-verification` `{ email }` ⇒ thành công hiện "If this email has an account, we've sent a new link." / "Nếu email có tài khoản, chúng tôi đã gửi link mới."; khoá nút 60 giây sau khi bấm. Khi `AUTH_EMAIL_TAKEN`: thêm 2 link "Đăng nhập" (chuyển chế độ login, giữ email) và "Quên mật khẩu".
5. **forgot-password, reset-password, verify-email, ProfileScreen (đổi mật khẩu)**: dùng `authErrorMessage`; reset-password và đổi mật khẩu dùng `checkPassword` trước khi gửi. Xoá `mapAuthCode` trong ProfileScreen.
6. **callback**: dùng `authErrorMessage` cho mã OAuth (giữ giao diện V4-02).
7. **Backend `Register`**: `throw new AppException("AUTH_EMAIL_INVALID", 400, "Invalid email format or disposable email not allowed")` và `throw new AppException("AUTH_EMAIL_DOMAIN_INVALID", 400, "Email domain does not exist")` (giữ HTTP 400 và `message`).
8. Không đổi luồng (vẫn gọi cùng endpoint, vẫn chuyển trang như cũ).

## 5. Test
- Jest `authErrors.test.ts`: mỗi mã ở bảng ⇒ EN và VI khác rỗng, khác nhau; `status 500` với `message: "NullReferenceException…"` ⇒ câu chung (không chứa "Null"); `RATE_LIMIT_EXCEEDED` có `retryAfterSeconds: 42` ⇒ chứa "42"; dữ liệu cũ dạng `{ code }` vẫn đọc được.
- Jest `passwordPolicy.test.ts`: `"Abcdefghi1!"` ⇒ `[]`; `"short"` ⇒ có `min`,`digit`,`upper`,`special`; mật khẩu 129 ký tự ⇒ có `max`; có dấu cách vẫn hợp lệ.
- Jest `AuthScreen`: mock fetch trả 401 `{ errorCode: "AUTH_EMAIL_NOT_VERIFIED" }` ⇒ thấy nút gửi lại; bấm ⇒ gọi `resend-verification`. Trang `vi` không chứa chữ "Invalid".
- Integration BE: `Register` email đuôi tạm thời ⇒ 400 `AUTH_EMAIL_INVALID`.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `npm test -- authErrors passwordPolicy AuthScreen` (trong `frontend`) | PASS |
| `scripts/verify.ps1` | PASS |
| Tay, trang `/en/login` và `/vi/login`: sai mật khẩu, chưa xác minh, email đã có, mật khẩu yếu, tắt mạng | Đúng câu, đúng ngôn ngữ |

## 7. Việc chủ dự án làm tay
Deploy BE + FE; thử tay bảng 6.

## 8. Commit
`fix(auth): V4-03 thông báo lỗi đăng nhập/đăng ký rõ ràng EN/VI, gửi lại email xác minh, kiểm mật khẩu trước khi gửi`
