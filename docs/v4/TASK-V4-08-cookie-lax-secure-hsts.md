# TASK-V4-08 — Cookie `SameSite=Lax` + `Secure`, bật HSTS

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V4-02 (đã sửa `ClearAuthCookies`), V4-06 (đã tách `WriteSessionCookie`) |
| Effort | L |
| Xử lý | S5, S6 |
| Skill | `security-review`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
1. Production: `vitale_jwt`, `vitale_refresh_token`, `vitale_session` đều `Secure; HttpOnly; SameSite=Lax`.
2. Development (`ASPNETCORE_ENVIRONMENT=Development`): như hiện tại (`Secure` tắt, `Lax`) ⇒ chạy `http://localhost` được.
3. Mọi phản hồi API ngoài Development có `Strict-Transport-Security: max-age=86400`. Trang tĩnh `vitale.com.vn` cũng có header này (qua `_headers`).
4. Đăng nhập email, Google, Facebook, làm mới phiên, đăng xuất trên production vẫn chạy.

## 2. Hiện trạng (đã xác minh)
- `backend/WebApi/Controllers/AuthController.cs`: `WriteAuthCookies` (~dòng 693) và `ClearAuthCookies` (~dòng 720) dùng `Secure = isProduction`, `SameSite = isProduction ? None : Lax`; `IsProductionCookieMode` (~dòng 660) = môi trường khác `Development`.
- `backend/WebApi/Middleware/AnonymousIdentityMiddleware.cs` (sau V4-06 là `WriteSessionCookie`): `isSecure = COOKIE_DOMAIN không chứa "localhost"` (thiếu biến ⇒ `"localhost"` ⇒ **không Secure**); `SameSite = isSecure ? None : Lax`; chỉ đặt `Domain` khi `COOKIE_DOMAIN` khác `localhost`.
- `ClearAuthCookies` xoá `vitale_session` chỉ với `Path = "/"` (không `Domain`).
- `backend/WebApi/Program.cs` ~dòng 682–690: middleware "Security headers" đặt `X-Content-Type-Options`, `X-Frame-Options`, `X-XSS-Protection`, `Referrer-Policy`, `X-Trace-Id`. Không có HSTS.
- `frontend/public/_headers`: khối `/*` có 4 header bảo mật, không HSTS.
- Vì sao `Lax` đủ: FE `vitale.com.vn` và API `api.vitale.com.vn` **cùng site** (cùng tên miền gốc) ⇒ trình duyệt vẫn gửi cookie `Lax` với `fetch(..., { credentials: 'include' })`. OAuth Google/Facebook quay về bằng **GET điều hướng cả trang** ⇒ cookie `Lax` vẫn được gửi. Cookie tương quan OAuth (`.AspNetCore.Correlation.*`) do thư viện tự đặt — **không đụng**.
- Ảnh hưởng đã biết: bản xem trước khác tên miền (`*.workers.dev`) sẽ **không** đăng nhập được nữa (khác site). Chấp nhận.

## 3. Phạm vi file
`backend/WebApi/Controllers/AuthController.cs`, `backend/WebApi/Middleware/AnonymousIdentityMiddleware.cs`, `backend/WebApi/Program.cs`, `frontend/public/_headers`, TẠO `backend/WebApi.IntegrationTests/CookieFlagsTests.cs`, `docs/v4/PROGRESS.md`.

## 4. Các bước
1. `AuthController`: trong `WriteAuthCookies` và `ClearAuthCookies` thay cả 4 chỗ `SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax` bằng `SameSite = SameSiteMode.Lax`. Giữ `Secure = isProduction`.
2. `ClearAuthCookies`: dòng xoá `vitale_session` dùng cùng `Domain` như lúc ghi (đọc `COOKIE_DOMAIN`, khác `localhost` ⇒ đặt `Domain`), `Path = "/"`.
3. `AnonymousIdentityMiddleware.WriteSessionCookie`: `Secure = !env.IsDevelopment()` (lấy `IWebHostEnvironment` từ `ctx.RequestServices`), `SameSite = SameSiteMode.Lax`. Giữ nguyên logic `Domain`, `MaxAge`, `HttpOnly`, `Path`.
4. `Program.cs` middleware "Security headers": thêm
   ```csharp
   if (!app.Environment.IsDevelopment())
       ctx.Response.Headers["Strict-Transport-Security"] = "max-age=86400";
   ```
   **Không** `includeSubDomains`, **không** `preload`. Không dùng `UseHsts()` (nó bỏ qua `localhost` và cần cấu hình thêm — 1 dòng header là đủ).
5. `frontend/public/_headers` khối `/*`: thêm dòng `  Strict-Transport-Security: max-age=86400`.
6. Không đổi cookie staff (`StaffAuthController`, đã `Lax` + `Secure`).

## 5. Test (`CookieFlagsTests.cs`, `[Collection("api")]`)
1. Đăng nhập email (tài khoản đã xác minh, mẫu `AvatarTests.MemberAsync`) ⇒ đọc mọi header `Set-Cookie`: `vitale_jwt` và `vitale_refresh_token` chứa `samesite=lax`, `secure`, `httponly` (so không phân biệt hoa thường), **không** chứa `samesite=none`.
2. `GET /api/v1/gamification/status` không cookie ⇒ `Set-Cookie: vitale_session` chứa `secure`, `samesite=lax`.
3. `GET /api/v1/collections` ⇒ có header `Strict-Transport-Security: max-age=86400`.
4. `POST /api/v1/auth/logout` ⇒ `Set-Cookie` xoá cả 3 cookie (giá trị rỗng, ngày hết hạn quá khứ).
5. Chạy lại `AuthFlowTests`, `HardeningTests`. (Môi trường test của `ViTaleApiFactory` không phải `Development` ⇒ đã `Secure` từ trước; nếu test nào hỏng vì `Lax` ⇒ DỪNG, ghi FINDINGS, hỏi.)

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~CookieFlags\|FullyQualifiedName~AuthFlow"` | PASS |
| `scripts/verify.ps1` | PASS |
| Sau deploy: `curl -sI https://api.vitale.com.vn/api/v1/collections \| grep -i strict` | `strict-transport-security: max-age=86400` |
| Sau deploy: `curl -sI https://vitale.com.vn/ \| grep -i strict` | như trên |
| Tay (Chrome + Safari iPhone): đăng nhập email, Google, Facebook; F5; để 20 phút rồi thao tác (làm mới phiên); đăng xuất | Đều chạy |

## 7. Việc chủ dự án làm tay
1. Deploy BE và FE (thứ tự tuỳ ý).
2. Thử tay dòng cuối bảng 6.
3. **Sau 7 ngày không có sự cố**: giao agent 1 commit nhỏ đổi `max-age=86400` ⇒ `max-age=31536000` ở cả `Program.cs` và `_headers` (commit `chore(security): V4-08 nâng HSTS lên 1 năm`). Không thêm `includeSubDomains` trừ khi đã chắc mọi tên miền con đều chạy HTTPS.

## 8. Commit
`fix(security): V4-08 cookie SameSite=Lax + Secure, bật HSTS 1 ngày`
