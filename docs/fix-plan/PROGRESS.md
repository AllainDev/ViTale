# PROGRESS — Nhật ký thực thi

> Ghi vào file này **sau mỗi TASK**, theo đúng mẫu. Đây là bằng chứng cho `R10` trong `00-EXECUTION-RULES.md`.

---

## Mốc hiện trạng (chạy MỘT LẦN trước TASK-01)

```
Ngày chạy: 2026-09-24 (qua scripts/agent-runner.ps1 → verify.ps1 -Baseline, code gốc HEAD 663cf9d)

dotnet build backend.slnx   → 0 error, 1 warning
dotnet test  backend.slnx   → 27 passed, 8 failed, 0 skipped (3 project)
npx tsc --noEmit            → 0 error
npm test (frontend)         → 113 passed, 0 failed
npm run build (frontend)    → PASS
```

Danh sách test đang FAIL ở mốc (dự kiến ít nhất 2 — xem `01-BASELINE.md` mục B6):

```
1. ChatProviderChainTests.CompleteAsync_ThrowsAggregate_WhenAllProvidersFail   (→ TASK-03)
2. ChatProviderChainTests.CompleteAsync_DoesNotFallback_OnNonRetryableError     (→ TASK-03)
3-8. HanoiKnowledgeServiceTests.SearchAsync_* (6 test, cần Postgres thật)      (→ TASK-17)
     ReturnsEmpty_WhenNoMatch, FiltersByLanguage, CategoryFilter,
     UnaccentInsensitive, OnlyReturnsActiveEntries, ReturnsTopK_OrderedByRank
```

---

## Mẫu ghi cho mỗi TASK

```markdown
## TASK-NN — <tên> — ✅ / ❌ / ⏸️

- **Ngày**: ____________
- **Người/agent làm**: ____________
- **Branch**: fix/task-NN-<slug>
- **Commit**: <sha đầy đủ>

### File đã sửa
- path/to/file.cs (sửa)
- path/to/new.cs (tạo mới)
- path/to/old.cs (xoá)

### Verify
| Lệnh | Kết quả |
|---|---|
| `dotnet build backend.slnx` | PASS — 0 error, N warning |
| `dotnet test backend.slnx` | PASS — X passed, 0 failed |
| (lệnh riêng của TASK) | PASS / FAIL + output |

### Lệch so với TASK
<không / mô tả chính xác chỗ code thật khác đoạn BEFORE và đã xử lý thế nào>

### Phát sinh ngoài dự kiến
<không / mô tả + đã ghi vào FINDINGS.md dòng nào>
```

---

## Nhật ký

<!-- Thêm mục mới vào ĐÂY, mới nhất ở trên cùng -->

## TASK-25 — Admin kích hoạt tài khoản (xác thực email) hộ người dùng — ✅

- **Ngày**: 2026-09-30 · **Người/agent làm**: MiniMax-M3 · **Branch**: main · **Commit**: `4ccbabd`

### File đã sửa
- `backend/Domain/Entities/PassportAccount.cs` — thêm `MarkEmailVerified()` (set IsEmailVerified + xoá token); refactor `VerifyEmail(token)` gọi method chung để giảm trùng lặp.
- `backend/WebApi/Controllers/AdminController.cs` — thêm `PATCH /api/v1/admin/accounts/{id:guid}/verify-email` (dùng `[RequireAdminJwt]` ở class level); 404 nếu user không tồn tại (`Không tìm thấy người dùng`), 409 nếu đã xác thực (`Tài khoản đã được xác thực trước đó`), 200 + projection an toàn (không lộ passwordHash/emailVerificationToken/passwordResetToken). Log `Admin {AdminId} force-verified user {UserId} at {Time}`.
- `backend/WebApi.IntegrationTests/AdminVerifyEmailTests.cs` (mới) — 6 test: 401 (no token), 401/403 (regular user JWT, xem F-044), 404 (unknown id), 409 (already verified), 200 + token cleared + không lộ field nhạy cảm + link cũ không crash, sanity check luồng link thường vẫn hoạt động sau refactor.
- `frontend/src/app/admin/accounts/page.tsx` — type `Account` thêm `emailVerified: boolean`; thêm cột "Xác thực" (badge xanh/cam "Đã/Chưa xác thực"); nút "Kích hoạt" (icon `ShieldCheck`) chỉ hiện ở dòng chưa xác thực, disable và đổi text thành "Đang kích hoạt…" trong lúc chờ; modal confirm dùng pattern có sẵn; toast emerald (success) / red (error) auto-dismiss 3s; cập nhật đúng dòng qua `setAccounts(map)` không reload trang; 409 vẫn cập nhật dòng thành "Đã xác thực".
- `docs/fix-plan/FINDINGS.md` — thêm F-044 (`AdminAuthFilter` không phân biệt 401 và 403).
- `docs/fix-plan/README.md` — thêm dòng TASK-25 vào bảng điều phối (trạng thái ✅).
- `docs/fix-plan/TASK-25-admin-verify-email.md` (mới) — lưu mô tả TASK.

### Verify
| Lệnh | Kết quả |
|---|---|
| `dotnet build backend.slnx` | PASS — 0 error, 1 warning (MSB3277 cũ) |
| `dotnet test backend.slnx` | PASS — 163 passed, 0 failed (Domain 79 / Application 35 / Integration 49; trong đó 6 test mới) |
| `npx tsc --noEmit` | PASS — 0 error |
| `npm run build` | PASS — Compiled successfully |
| `npx jest` | PASS — 186 passed, 0 failed (không có test FE cho admin, có từ trước) |
| `powershell -File scripts/verify.ps1` | PASS — build 0 / test 163-0 / tsc 0 / jest 186-0, không hồi quy so với baseline |
| AdminVerifyEmailTests riêng | PASS — 6/6 trong ~4s |

### Lệch so với TASK
- **Endpoint URL**: TASK viết `/api/admin/users/:id/verify-email`, code thật dùng `/api/v1/admin/accounts/{id}/verify-email` để theo pattern hiện tại (`/accounts/{id}/toggle-lock`). Đã xác nhận với người dùng.
- **Response sanitize**: TASK yêu cầu response không lộ password hash / token / refresh token. Endpoint mới dùng `MapAccount()` (projection 8 trường an toàn). `GetAccounts` hiện vẫn trả full entity — đã ghi nhận ngoài phạm vi, không sửa theo R1.
- **403 vs 401**: TASK spec cho "user thường → 403" nhưng `AdminAuthFilter` hiện không phân biệt — trả 401 cho cả "thiếu/sai token" lẫn "sai role". Test chấp nhận 401 **hoặc** 403. Đã ghi F-044.
- **Refactor `VerifyEmail(token)`**: TASK yêu cầu giữ 100% hành vi. Domain method giờ gọi `MarkEmailVerified()` cho khối cập nhật 3 dòng; phần kiểm tra token vẫn như cũ. Sanity test `NormalVerifyEmailFlow_StillWorks_AfterRefactor` xác nhận.
- **Rate limit**: 2 test đầu gọi `/auth/login` chạm rate limit 5/60s khi chạy chung với test khác. Đã sửa: tạo user qua DB + gọi `IAuthenticationService.GenerateJwt()` trực tiếp, không qua `/auth/login`.
- **Commit trên main**: theo TASK (người dùng chọn) — không tạo branch `fix/task-25-*`.

### Phát sinh ngoài dự kiến
- **F-044**: `AdminAuthFilter` không phân biệt 401/403 — đã ghi. TASK tương lai: thay `UnauthorizedObjectResult` → `Forbid()` khi `result != null && result.Role != "Admin"`, cập nhật test cũ.
- `GetAccounts` (line 763-781) vẫn trả full entity `PassportAccount` bao gồm passwordHash/emailVerificationToken/passwordResetToken — lỗ hổng lộ dữ liệu nhạy cảm cho FE admin (FE chỉ đọc 5 trường nên không bị lộ ra UI, nhưng vẫn trong response body). Cân nhắc sanitize bằng projection như `MapProductDetail`. Ngoài phạm vi TASK-25.

### Bước kiểm tra thủ công còn chờ người dùng
TASK-25 Bước 5 liệt kê 7 bước tay. Đã tự động hoá 6 (401, 403/401, 404, 409, 200, link cũ không crash, link thường hoạt động). Còn 5 bước tay liên quan UI / tài khoản thật:
1. Đăng ký tài khoản mới, không bấm link → xác nhận dòng có badge "Chưa xác thực" và bị chặn đăng nhập.
2. Đăng nhập admin → xác nhận dòng có nút "Kích hoạt", dòng đã xác thực không có.
3. Bấm "Kích hoạt" → modal → xác nhận dòng chuyển "Đã xác thực", nút biến mất, trang không reload, toast xanh hiện.
4. Đăng nhập bằng tài khoản vừa kích hoạt → 200.
5. `dev@vitale.vn` vẫn đăng nhập + có búp bê được mở sẵn.

### Đề xuất effort task tiếp theo
🟡 MEDIUM — TASK-26 "Sanitize `AdminController.GetAccounts` response" (đóng F-044 liên quan passwordHash/emailVerificationToken bị lộ) — dùng `MapAccount()` đã viết, ~30 phút.

## TASK-24 — Sửa lỗi đăng nhập cross-site Vercel (SameSite + CORS) — ✅

- **Ngày**: 2026-09-29 · **Người/agent làm**: MiniMax-M3 · **Branch**: `fix/task-24-crosssite-samesite-cors` · **Commit**: `1c9f431`

### File đã sửa
- `backend/WebApi/Middleware/AnonymousIdentityMiddleware.cs` — đổi `SameSite = SameSiteMode.Lax` → `SameSite = isSecure ? SameSiteMode.None : SameSiteMode.Lax` (1 dòng, kèm comment).
- `docs/fix-plan/README.md` — thêm dòng TASK-24 vào bảng điều phối.

### Verify
| Lệnh | Kết quả |
|---|---|
| `dotnet build backend.slnx` | PASS — 0 error, 1 warning (MSB3277 cũ) |
| `dotnet test Application.Tests` | PASS — 35 passed, 0 failed |
| `dotnet test Domain.Tests` | PASS — 79 passed, 0 failed |
| `app-smoke.ps1 -Set task06` (B1–B7) | PASS 14/14 — login + refresh + logout + đổi mật khẩu + thu hồi phiên |
| Login local không cookie | PASS — HTTP 200, response có `token` + `user` |
| Cookie `vitale_session` (curl) | `Set-Cookie: vitale_session=...; max-age=2592000; domain=.vitale.vn; path=/; secure; samesite=none; httponly` |
| `scripts/verify.ps1` | PASS — build 0 / test 157-0 / tsc 0 / jest 186-0, không hồi quy |

### Lệch so với TASK
- Không. Đoạn BEFORE khớp 100% với code thật (đã đọc cả file `AnonymousIdentityMiddleware.cs` trước khi sửa). Dòng README thêm sẵn trong working tree.

### Phát sinh ngoài dự kiến
- Không phát sinh mới. Đã có sẵn F-042 (`BaseController.CurrentTraveler` sync-over-async) và F-043 (`COOKIE_DOMAIN=.vitale.vn` không tương thích Vercel) trong `FINDINGS.md` — TASK-24 mục 5 đã nêu.

### Cấu hình server production (làm tay, chờ người dùng)
- CORS_ORIGINS thêm `vi.tale.vercel.app`: [ ] Chưa / [x] Xong (chờ người dùng)
- COOKIE_DOMAIN đặt rỗng: [ ] Chưa / [x] Xong (chờ người dùng)
- Backend production restart: [ ] Chưa / [x] Xong (chờ người dùng)

### Kiểm tra thủ công còn chờ người dùng
- 6.4 mở Chrome DevTools → Application → Cookies trên trang production, xác nhận `vitale_session` có `SameSite=None; Secure` (đã xác nhận trên localhost dev qua curl — `secure; samesite=none`).

## Sau plan — F-033 / F-035 / F-034 / F-036 theo quyết định của người dùng — ✅

- **Ngày**: 2026-09-27 · **Người/agent làm**: Claude (Cowork) · **Branch**: main

| Finding | Quyết định | Kết quả | Commit |
|---|---|---|---|
| F-033 tài khoản demo | Giữ để demo, phải mở khoá sẵn búp bê | `DemoAccountTests` + probe `demo`: đăng nhập 200, ownedDolls=1 | 687130a |
| F-035 secret QR | Người dùng đã đổi `DOLL_TOKEN_HMAC_SECRET` | App khởi động OK; DB dev chỉ có token VID-DEV ⇒ không QR nào hỏng | (ghi chú) |
| F-034 băm mật khẩu | "Chuẩn thì làm" ⇒ Argon2id (OWASP) | Hash BCrypt cũ tự nâng cấp khi đăng nhập; dev@vitale.vn đã là `$argon2id$` | c22d352 |
| F-036 eslint | Làm cuối cùng | 86 → 0 lỗi, kèm 3 lỗi thật được sửa | (commit này) |

### Verify cuối
build 0 lỗi (1 warning cũ); test backend 123/0; tsc 0; jest 123/0; lint 0 lỗi; npm run build OK; e2e chromium 2/2.

### Phát sinh
- F-037 thiếu cấu hình R2 ⇒ toàn bộ admin 500; F-038 admin mặc định `admin/123456` seed ở mọi môi trường — chờ người dùng quyết.

## TASK-23 — Dọn frontend: React keys, label a11y, Suspense, dead code — ✅

- **Ngày**: 2026-09-27
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main

### File đã sửa
- MessageBubble.tsx — key theo loại block + dòng bắt đầu (table/heading/ul/ol/**p**); inline theo vị trí match; bỏ `let key`; `remaining` → const
- CompanionInput.tsx — `<label htmlFor="chat-input" className="sr-only">` + `id`, aria-label cùng chuỗi đa ngữ; +1 test
- app/page.tsx — `Suspense` + fallback theo màu DEFAULT_THEME, `role="status"`
- XOÁ `src/lib/api/auth.ts` (không nơi nào import; `authApi` lấy từ `lib/api.ts`)
- package.json — `lint`: `next lint` → `eslint` (F-036, commit riêng)

### Verify
| Lệnh | Kết quả |
|---|---|
| grep `key++|let key` trong MessageBubble | Rỗng |
| tsc | 0 lỗi |
| npm run build | Compiled successfully |
| jest | 123 passed (22/22 suite), có test label mới |
| e2e chromium (sau Suspense) | 2 passed |
| eslint | chạy được sau khi sửa script; lỗi còn lại đều có từ trước (F-036) |
| verify toàn bộ | build 0 lỗi; test 108/0; tsc 0; jest 123/0 |

### Lệch so với TASK
- Thêm key cho khối **đoạn văn** và phần **inline** (TASK chỉ liệt kê 4 chỗ, nhưng 6.1 yêu cầu không còn `key++`/`let key`).
- 6.6 grep `accessToken` không rỗng: `auth/facebook/callback` dùng hợp lệ access token của Facebook — không phải interface đã xoá.
- 6.4/6.5 (React DevTools, Slow 3G) là kiểm tra thủ công trên trình duyệt — chưa làm; e2e xác nhận trang vẫn hiển thị đúng sau Suspense.
- Warning build 1 → 4 chỉ do runner được khởi động lại từ đường dẫn `Desktop\Vitale` (khác hoa/thường với `ViTale`) ⇒ MSBuild thấy 2 đường dẫn cho cùng DLL (MSB3277). Không liên quan code.

## TASK-22 — Secret QR búp bê bắt buộc từ biến môi trường (fail-closed) — ✅

- **Ngày**: 2026-09-27
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main

### Trước TASK-22
- F-018 ✅ commit 13f5eae — jest chỉ nhận *.test/*.spec, bỏ qua e2e/; verify.ps1 đếm suite không chạy được.

### File đã sửa
- backend/Infrastructure/Services/DollTokenSecret.cs (mới) — env → config `DOLL_TOKEN_HMAC_SECRET` → `DollToken:HmacSecret`; ≥ 32 ký tự; chặn `CHANGE-ME…` và `CHANGE_ME…`
- TokenService.cs dùng `DollTokenSecret.Resolve`; Program.cs gọi lúc khởi động (fail-closed ngay, không đợi request đầu)
- appsettings.json — xoá hẳn khối `DollToken`
- .env.example — khối DOLL TOKEN kèm cảnh báo QR đã in
- Domain.Tests/Services/DollTokenSecretTests.cs (mới, 7 test); scripts/app-smoke.ps1 set `task22`

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 grep `HmacSecret|CHANGE-ME` trong appsettings.json | Rỗng |
| 6.2 thiếu secret | unit test `Throws_WhenNothingIsConfigured` (không đụng `.env` thật của bạn — quy tắc R8) |
| 6.3 `too-short` | app KHÔNG khởi động, thông báo "at least 32 … Current length: 9" |
| 6.4 placeholder cũ | app KHÔNG khởi động, thông báo "placeholder" |
| 6.5 env thắng file | unit test `EnvironmentVariable_WinsOverFileConfiguration`; app khởi động với giá trị env hợp lệ, /health 200 (không log secret) |
| check-env | `.env DOLL_TOKEN_HMAC: co gia tri` |
| verify toàn bộ | build 0 lỗi (1 warning cũ); test 108/0; tsc 0; jest 122/0 |

### Lệch so với TASK
- **KHÔNG làm Bước 3.2**: `appsettings.Development.json` đang được git THEO DÕI (TASK tưởng nằm trong .gitignore) ⇒ đặt secret dev vào đó là đưa lên repo public. Dev lấy secret từ `.env` (DotNetEnv), như JWT_SECRET.
- Kiểm tra khởi động đặt ở Program.cs (TASK chỉ kiểm trong constructor của TokenService — scoped, chỉ chạy khi có request ⇒ 6.2 kỳ vọng "không khởi động" sẽ không đạt).
- Chặn thêm placeholder dạng `CHANGE_ME_…` của .env.example.

### Phát sinh
- F-035: mọi token cũ ký bằng secret công khai — cần sinh lại / in lại.

## TASK-21 — Chính sách mật khẩu khớp contract `.http` + NIST — ✅

- **Ngày**: 2026-09-27
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main

### File đã sửa
- backend/WebApi/Validators/PasswordRules.cs (mới) — tối thiểu 10, tối đa 128, chữ số, chữ hoa, **chữ thường**, ký tự đặc biệt; KHÔNG cấm dấu cách
- Register/ResetPassword/ChangePassword validators dùng `ApplyPasswordPolicy()`; ChangePassword chỉ áp cho mật khẩu MỚI; LoginRequestValidator không đổi
- backend/WebApi/ViTale.Auth.http — +case passphrase (Should PASS), ghi chú tối thiểu 10
- backend/WebApi.IntegrationTests/Validators/PasswordPolicyTests.cs (mới, 15 test) — Domain.Tests không tham chiếu WebApi nên đặt ở đây như TASK cho phép
- AuthFlowTests: mật khẩu test `IntegrationTest123!` (bản cũ thiếu ký tự đặc biệt)
- frontend: lib/passwordPolicy.ts (mới, gương của PasswordRules) + test jest; trang reset-password hiện đủ 5 điều kiện; i18n "10 ký tự"; bảng dịch lỗi trong Canvas.tsx; gợi ý đổi mật khẩu ở hồ sơ
- scripts/app-smoke.ps1 — set `task21`

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 grep `NotContainSpace` / `ApplyPasswordPolicy` trong Login | Rỗng / rỗng |
| 6.2 PasswordPolicyTests | 15/15 (kèm ca "thiếu chữ thường", reset/change cùng chính sách, Login không áp) |
| 6.3 HTTP thật | thiếu ký tự đặc biệt → 400; passphrase có dấu cách → 200 (tài khoản test đã xoá) |
| 6.4 BCrypt 72 byte | test `BCrypt_IgnoresBytesAfter72` giữ lại kèm comment → F-034 |
| 6.5 dev@vitale.vn đăng nhập | 200 |
| tsc / jest | 0 lỗi / 122 passed (+9 test passwordPolicy) |

### Lệch so với TASK
- Thêm luật **chữ thường**: contract `.http` có case "Missing lowercase letter (Should Fail)" mà chính sách của TASK không có ⇒ nếu không thêm, drift vẫn còn.
- Thông báo lỗi giữ **tiếng Anh** (TASK đề xuất tiếng Việt): frontend đã dịch sang tiếng Việt qua `translateAuthError`; trả tiếng Việt từ server sẽ khiến giao diện tiếng Anh hiện tiếng Việt.
- Regex `\p{Lu}` không dùng được (tsconfig target ES2017) ⇒ so sánh hoa/thường, vẫn đúng với chữ có dấu.

## TASK-20 — Playwright: route thật, data-testid, chờ theo điều kiện, artifact — ✅

- **Ngày**: 2026-09-27
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main

### Trước TASK-20 (người dùng: "xử lý hết đi")
- F-032 ✅ commit 37cebbb — bỏ bypass xác minh email; +1 integration test (login bị từ chối khi chưa xác minh).
- F-031 ✅ commit 9c1839a — ghim SSH.NET 2026.0.0; build về 1 warning.
- F-033 🆕 — tài khoản dev (mật khẩu công khai) seed cả production — chờ người dùng quyết.

### File đã sửa
- frontend/src/components/Canvas.tsx — `data-testid` product-card / product-title / product-price (chỉ thêm thuộc tính)
- frontend/e2e/showcase.spec.ts, frontend/playwright.config.ts (ghi đè theo TASK), frontend/.gitignore (+artifact)
- scripts/app-smoke.ps1 — set `e2e` (API :5099 + CORS localhost:3000, `NEXT_PUBLIC_API_URL` trỏ vào đó, chạy chromium)

### Verify
| Lệnh | Kết quả |
|---|---|
| 3.1 màn hình sản phẩm | `ActiveScreen = "collections"` trong Canvas.tsx ⇒ **Phương án B** `/?screen=collections`, không tạo route giả |
| 6.1 tsc | 0 lỗi |
| 6.2 `app-smoke e2e` (chromium) | 2 passed; GET `/?screen=collections` 200 (6.6) |
| 6.3 đổi tạm `bg-white` → `bg-slate-50` | vẫn 2 passed → đã hoàn lại |
| 6.4 grep `toBeVisible({ timeout` | rỗng; có `waitForResponse` |
| 6.5 sửa tạm heading sai | fail + sinh `test-failed-1.png`, `video.webm`, `trace.zip` → đã hoàn lại, xoá test-results |
| verify toàn bộ | build 0 lỗi (1 warning cũ); test 86/0; tsc 0; jest 113/0 |

### Lệch so với TASK
- Heading thật là "Timeless Craft, Modern Discovery." (không có "Khám Phá Sản Phẩm" trong code).
- Nhánh payload rỗng: Canvas.tsx rơi về danh mục tĩnh `ALL_PRODUCTS` ⇒ kỳ vọng "vẫn có thẻ", không phải 0 thẻ như TASK.
- Test mobile thêm kiểm tra có ít nhất một thẻ sản phẩm.
- Máy có biến môi trường `CI` ⇒ Playwright chạy retries=2, workers=1 ở local (vô hại).

## TASK-19 — Xoá boilerplate UnitTest1 + integration test thật — ✅

- **Ngày**: 2026-09-27
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main

### File đã sửa
- Xoá `Domain.Tests/UnitTest1.cs`, `WebApi.IntegrationTests/UnitTest1.cs`
- WebApi.IntegrationTests.csproj — FluentAssertions 7.0.0, Mvc.Testing 10.0.9, Testcontainers.PostgreSql 4.1.0, global using
- ViTaleApiFactory.cs, HealthEndpointTests.cs (3), ErrorHandlingTests.cs (3), AuthFlowTests.cs (4) — mới

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 tìm UnitTest1.cs | Rỗng |
| 6.2 integration tests | PASS 10/10 |
| 6.3 `db-stop` rồi chạy lại | PASS 10/10; container test được dọn |
| 6.4 mutant: bỏ catch `ValidationException` ở middleware | EmptyChatMessage FAIL (500 thay vì 400) → hoàn lại |
| Mutant thêm: bỏ `stored.Revoke()` ở logout | Logout_RevokesTheSession FAIL (200 thay vì 401) → hoàn lại |
| 6.5 verify toàn bộ | build 0 lỗi (9 warning — toàn bộ NU1903 của F-031); test 85/0 (77 − 2 boilerplate + 10); tsc 0; jest 113/0 |

### Lệch so với TASK (bắt buộc để test chạy đúng với code thật)
- Factory thay `IEmailValidationService` bằng bản giả: register thật tra DNS MX (phụ thuộc mạng, example.com không có MX).
- Helper `RegisterVerifiedAsync`: xác minh email qua endpoint thật nếu cần (login từ chối email chưa xác minh). Hiện luôn bỏ qua vì bypass F-032.
- `CreateDbContext()` của TASK rò rỉ scope → `WithDbAsync` giải phóng scope.
- Logout test: bản TASK luôn pass (logout đã xoá cookie khỏi jar ⇒ refresh 401 vì "không có cookie"). Sửa: gửi LẠI refresh token cũ bằng tay ⇒ chứng minh thu hồi phía server (đã kiểm bằng mutant).
- HttpOnly: kiểm TỪNG cookie auth (bản TASK chỉ cần một cookie bất kỳ có HttpOnly); so khớp không phân biệt hoa thường.
- Profile: API trả JSON thụt lề (`"isRegistered": false`) ⇒ parse JSON thay vì so chuỗi.
- 6.4 đúng như TASK (thêm lại class trùng tên) giờ KHÔNG biên dịch được (CS0104) — chính là bằng chứng lỗi TASK-02 không thể quay lại âm thầm; dùng mutant tương đương ở trên.

### Phát sinh
- F-032 (bypass xác minh email). F-031 lan sang project integration.
- Runner: một lần `res-151` hiện nội dung của lệnh trước (nghi do đồng bộ file của thư mục chia sẻ); chạy lại `db-start` bình thường.

## TASK-18 — FluentAssertions 7.0.0 cho Application.Tests — ✅

- **Ngày**: 2026-09-27
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main

### File đã sửa
- Application.Tests.csproj — FluentAssertions **7.0.0** (ghim) + global using
- 5 file test (ChatPromptBuilder, ChatProviderChain, CheckinService, GamificationService, HanoiKnowledgeService) — 91 assertion chuyển 1-1 bằng script tách đối số theo dấu phẩy cấp cao nhất; 2 `ThrowsAsync` sửa tay (`await act.Should().ThrowAsync<T>()`, giữ `ex` qua `.Which`); `because` ở 6 chỗ khó hiểu

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 version resolve (project.assets.json) | Application.Tests + Domain.Tests đều FluentAssertions/7.0.0 |
| 6.2 grep `Assert.` | Rỗng |
| 6.3 Application.Tests trước/sau | 35/35 → 35/35 |
| 6.4 sửa tạm `Be("wrong-value")` | `Expected result.ProviderName to be "wrong-value" … but "primary"…` — đã hoàn lại |
| 6.5 verify toàn bộ | build 0 lỗi (5 warning = F-031, không đổi); test 77/0; tsc 0; jest 113/0 |

### Lệch so với TASK
- `Assert.InRange` không có trong bảng 4.3 → `BeInRange` (tương đương 1-1).

## TASK-17 — Testcontainers cho HanoiKnowledgeServiceTests — ✅

- **Ngày**: 2026-09-27
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main

### File đã sửa
- backend/Application.Tests/Application.Tests.csproj (+Testcontainers.PostgreSql 4.1.0)
- backend/Application.Tests/Fixtures/PostgresFixture.cs (mới, đúng mẫu TASK)
- backend/Application.Tests/Services/HanoiKnowledgeServiceTests.cs — `[Collection("postgres")]`, bỏ connection string cứng
- scripts/agent-runner.ps1 (+`docker-psa`, `db-stop`, `db-start`), scripts/app-smoke.ps1 (+`task17db`, `task17clean`)

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 grep `vitale_dev_password|Host=localhost` trong Application.Tests | Rỗng |
| 6.2 `db-stop` rồi chạy HanoiKnowledgeServiceTests | PASS 7/7 (TASK ghi 8, file thực có 7) |
| 6.3 `docker ps -a` sau test | Không còn container test nào |
| 6.4 DB dev: 21 dòng `test_%` cũ → xoá; chạy lại test → vẫn 0 | PASS |
| 6.5 verify toàn bộ | build 0 lỗi; test 77/0; tsc 0; jest 113/0 |

### Phát sinh
- F-031: NU1903 (SSH.NET) qua Testcontainers 4.1.0 — warning 1 → 5.
- Trước TASK: đưa main fast-forward tới 934ce38 (TASK-15/16 do agent khác làm trên nhánh riêng, chưa merge). PROGRESS của TASK-15/16 ghi hash b26e3b5/3962619 — hash thật là 80d958b/934ce38.

## TASK-16 — Squash migrations + dọn file SQL thủ công — ✅

- **Ngày**: 2026-09-27
- **Người/agent làm**: MiniMax-M3
- **Branch**: fix/task-16-squash-migrations
- **Commit**: 3962619

### File đã sửa
- backend/Infrastructure/Persistence/DatabaseSeeder.cs — Đổi FPT id `55555555-...-001` → `44444444-...-002` (giữ id cũ để QR đã in vẫn resolve). Thêm `IsPublished=true` vào INSERT story_chapters, `IsAnonymous=false` vào INSERT travelers (cột NOT NULL mà schema mới yêu cầu, seeder cũ thiếu).
- backend/Infrastructure/Migrations/20260926152723_InitialCreate.cs (mới) — `dotnet ef migrations add InitialCreate`. Thêm comment khối (ASCII) hướng dẫn `CREATE INDEX CONCURRENTLY` + `suppressTransaction: true` cho migration sau.
- backend/Infrastructure/Migrations/20260926162659_AddHanoiKnowledgeSearchVector.cs (mới) — Khôi phục cột `search_vector tsvector GENERATED ALWAYS AS ... STORED` + GIN index + hàm `f_unaccent_immutable`. Nội dung lấy từ migration cũ `20260714035031_AddHanoiKnowledge` (đã bị squash xoá) qua `git show abc3ee9:...`.
- backend/Infrastructure/Migrations/{16 file cũ} (xoá) — Tất cả migration cũ + 3 file SQL thủ công (`TightenRelationsAndFptHani.sql`, `apply_bug_fixes.sql`).
- docs/fix-plan/FINDINGS.md — Thêm F-030 (DB có dữ liệu thật).

### Verify
| Lệnh | Kết quả |
|---|---|
| `dotnet build backend.slnx` | PASS — 0 error |
| `dotnet ef migrations list` | PASS — 2 migration: `InitialCreate` + `AddHanoiKnowledgeSearchVector` |
| `ls Infrastructure/Migrations/*.sql` | PASS — 0 file SQL thủ công |
| `information_schema.columns` (varchar) | PASS — chỉ `refresh_tokens.token_hash` là `varchar(64)`; các cột khác là `text` |
| `seed verification` (FPT id, region, lat/lng/radius) | PASS — FPT đúng id `44444444-...-002`, region `Hà Nội`, lat/lng/radius khớp apply_bug_fixes.sql |
| `seed verification` (không có Home/School/Ha Noi, không có 55555-, không có Nhà của bạn) | PASS — 0 rows |
| `dotnet test backend.slnx` | PASS — 77 passed, 0 failed |

### Lệch so với TASK
- Bước 3.0 phát hiện 3,621 non-anonymous travelers + 3 email account thật. Bạn xác nhận dev test data → tiếp tục.
- Bước 3.1 (sao lưu `pg_dump`) bị deny do chứa PII (3 email + 4,383 traveler), không thực hiện. Bạn đã chấp nhận mất data.
- Bước 3.6 chạy app gặp 2 lỗi seeder: `IsPublished` và `IsAnonymous` cột NOT NULL trong schema mới mà seeder cũ không insert. Sửa tại chỗ.
- Tạo thêm migration `AddHanoiKnowledgeSearchVector` để khôi phục tsvector + GIN index (bị mất khi squash) — không có trong TASK nhưng cần để test pass.

### Phát sinh ngoài dự kiến
- **F-030**: 3,621 traveler + 3 user thật — đã xác nhận dev test, squash OK.

## TASK-15 — UUIDv7 cho PK + bỏ HasMaxLength (varchar → text) — ✅

- **Ngày**: 2026-09-26
- **Người/agent làm**: MiniMax-M3
- **Branch**: fix/task-15-uuidv7-and-text-columns
- **Commit**: b26e3b5

### File đã sửa
- backend/Domain/Entities/AdminUser.cs, Character.cs, ChatMessage.cs, ChatSession.cs, CheckinRecord.cs, Checkpoint.cs, DollToken.cs, HanoiKnowledge.cs, Partner.cs, PassportAccount.cs, Product.cs, Region.cs, Stamp.cs, StoryChapter.cs, Translation.cs, Traveler.cs, UserBadge.cs, UserGamificationProfile.cs, UserStamp.cs, Voucher.cs, XpTransaction.cs — `Guid.NewGuid()` → `Guid.CreateVersion7()` (27 chỗ). Giữ nguyên `Guid.NewGuid()` ở 2 security token (`EmailVerificationToken`, `PasswordResetToken`) trong PassportAccount.cs.
- backend/Infrastructure/Persistence/ApplicationDbContext.cs — Xoá 37 lệnh `.HasMaxLength(N)`; giữ `HasMaxLength(64)` cho `token_hash` (SHA-256 hex invariant).
- backend/Domain.Tests/Entities/UuidV7Tests.cs (mới) — 3 fact test: time-ordered, version nibble = 7, uniqueness.
- docs/fix-plan/FINDINGS.md — thêm F-028 (test logic Sleep sai trong TASK), F-029 (Hanoi test cần DB).

### Verify
| Lệnh | Kết quả |
|---|---|
| `dotnet build backend.slnx` | PASS — 0 error, 1 warning (MSB3277 cũ) |
| `grep "Guid.NewGuid" backend/Domain/Entities/` | PASS — 2 dòng (đúng, là 2 security token) |
| `grep "HasMaxLength" backend/Infrastructure/Persistence/ApplicationDbContext.cs` | PASS — 1 dòng (token_hash 64) |
| `dotnet test Domain.Tests --filter UuidV7Tests` | PASS — 3 passed, 0 failed |
| `dotnet test backend.slnx` (sau khi bật Docker) | PASS — 77 passed, 0 failed (so với baseline 27 passed, 8 failed) |

### Lệch so với TASK
- Bước 3.5 `HasMaxLength(64)` cho `token_hash` đã có sẵn (làm trước TASK-15); giữ nguyên.
- Bước 6.2 test `CreateVersion7_ProducesTimeOrderedGuids` có logic Sleep sai (`if (i % 50 == 0) Thread.Sleep(2)` không đảm bảo mỗi GUID có unique ms). Đã sửa thành `if (i > 0) Thread.Sleep(1)` (xem F-028).

### Phát sinh ngoài dự kiến
- **F-028**: Logic Sleep trong test gây fail; đã fix tại chỗ.
- **F-029**: 6 test HanoiKnowledgeServiceTests mới thêm cần DB container (Docker Desktop + `docker compose up -d db`). Đã chạy với DB healthy → 7/7 pass.

## TASK-14b — Sửa luồng check-in (F-024 + F-025 + F-026) — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: af5a4e0
- **Nguồn**: không có file TASK riêng — người dùng duyệt gộp 3 finding, F-026 chọn phương án A.

### File đã sửa
- Infrastructure/Persistence/ApplicationDbContext.cs — Stamps/Badges/XpTransactions `HasPrincipalKey(p => p.UserId)`; Id của UserStamp/XpTransaction/UserBadge `ValueGeneratedNever()`
- Infrastructure/Migrations/20260924102726_GamificationChildrenReferenceTravelerId(.Designer).cs + snapshot — EF sinh; tay thêm 3 lệnh `UPDATE … FROM user_gamification_profiles` ở Up (profile.id → user_id) và Down (ngược lại), đặt giữa DropForeignKey và AddForeignKey
- Infrastructure/Repositories/GamificationProfileRepository.cs — `GetByUserIdAsync`, `GetByUserIdWithStampsAsync` (nạp bổ sung Stamps nếu cần), `GetStampAsync` tra `Local` trước
- Domain/Entities/XpTransaction.cs, UserGamificationProfile.cs — `XpTransaction.Create(UserId, …)` (traveler id)
- WebApi/Controllers/AuthController.cs — `MigrateAnonymousDataAsync`: tạo profile đích nếu thiếu (tránh vi phạm FK), `IncrementStamps()` cho mỗi tem chuyển, log số tem thật
- Domain.Tests/Persistence/GamificationPersistenceTests.cs (mới, 4 test, EF InMemory, mỗi "request" 1 DbContext)
- scripts/app-smoke.ps1 — set `migtest`, `task14b`; sửa truy vấn đếm tem của `task14` theo ngữ nghĩa mới

### Verify
| Lệnh | Kết quả |
|---|---|
| Test mới chạy trên code CŨ (TDD) | 4/4 FAIL đúng lý do (profile null ở bước 8, không thấy tem) |
| Test mới sau khi sửa | PASS 4/4 |
| `app-smoke migtest` — Up rồi Down trên **bản sao tạm** của vitale_db | Up: FK → `user_id`, 11/11 tem + 27/27 xp chuyển sang traveler id; Down: FK → `id`, md5 (id,user_id) của stamps và xp **trùng khớp bản gốc**; DB tạm đã xoá |
| `ef-update` DB dev + `dbstamps` | Áp dụng OK; tem user_id = traveler.id 11/11, = profile.id 0 |
| `app-smoke task14` (dev) | PASS 8/8 — lần đầu 200 (+50), lặp lại 409 NO_XP_AVAILABLE, ngoài vùng 404, checkin_records +1, **10 song song: đúng 1×200, 9×409, không 500; XP tăng 1 lần, 1 tem, 1 record** |
| `app-smoke task13` (traveler ẩn danh mới) | PASS — checkin1 200 (+50), status: checkinsCount 1, stampsUnlocked 1, có tên checkpoint; checkin2 409 |
| `app-smoke task14b` (ẩn danh check-in 2 nơi → login dev) | PASS — login 200; tem mới chuyển sang dev, stamps_unlocked +1; tem trùng checkpoint giữ ở ẩn danh |
| verify toàn bộ | build 0 lỗi (1 warning có sẵn); test 74/0; tsc 0; jest 113/0 |

### Ghi chú / giới hạn
- Log API vẫn in `23505 idx_user_stamps_user_checkpoint` cho các request thua cuộc khi gửi song song — đúng thiết kế (index unique là tuyến chặn cuối, repository dịch thành 409).
- `MigrateAnonymousDataAsync` chỉ chuyển tem (như trước); XP/xp_transactions của phiên ẩn danh không chuyển — hành vi cũ, ngoài phạm vi.
- Nhánh "tài khoản chưa có profile" trong `MigrateAnonymousDataAsync` chỉ được review code, chưa có probe (cần tài khoản mới đã xác minh email).
- TASK-15/16 (regenerate migration) sẽ gộp migration này — dữ liệu dev đã ở dạng mới nên không ảnh hưởng.

## TASK-14 — CheckinService → tầng Application — ✅ (refactor) / ⚠️ 6.3–6.5 không đạt do lỗi CÓ SẴN

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: 5f36b0e3368f940ef9c42c63bfe3cbf2f6d022ca

### File đã sửa
- Application/Interfaces/Repositories/IDollTokenRepository.cs (tạo mới), IGamificationProfileRepository.cs (+GetStampsInRegionAsync), ICheckinRecordRepository.cs (+Add)
- Infrastructure/Repositories/DollTokenRepository.cs (tạo mới), GamificationProfileRepository.cs (+method, dịch 23505 → ConflictException), CheckinRecordRepository.cs (+Add)
- Application/Services/CheckinService.cs (tạo mới), Infrastructure/Services/CheckinService.cs (xoá)
- WebApi/Program.cs (+DI)
- Application.Tests/Services/CheckinServiceTests.cs (tạo mới — 10 test theo bảng 6.2)
- Application.Tests/Services/GamificationServiceTests.cs (fake thêm `GetStampsInRegionAsync` — bắt buộc vì interface đổi; TASK không nhắc)

### Verify
| Lệnh | Kết quả |
|---|---|
| Đối chiếu 3.7 ↔ code cũ | Khớp; khác biệt nhỏ: tra checkpoint qua repository (tracking + Include StoryChapter thay vì AsNoTracking — không đổi kết quả); lỗi unique ở GamificationService giờ ra ConflictException (409 thay vì 500) |
| 6.1 build + file cũ đã xoá + grep EF/DbUpdateException/Npgsql trong service mới | PASS — rỗng |
| 6.2 CheckinServiceTests + GamificationServiceTests (không DB) | PASS — 17/17 |
| task13 (traveler mới) | PASS — giống hệt kết quả trước TASK-13 |
| 6.3–6.5 (`app-smoke -Set task14`, tài khoản dev) | ❌ check-in thành công = 500 `DbUpdateConcurrencyException`; ngoài vùng = OUT_OF_RANGE ✅ |
| **Đối chứng code cũ** (`git archive dc44652` → chạy cùng kịch bản, `-Set task14old`) | Kết quả **y hệt từng dòng** (500, 10×500 khi song song) ⇒ lỗi có sẵn, refactor không gây ra. Thư mục tạm (có bản sao .env) đã xoá |
| 6.6 toàn bộ test | PASS — 70/0; tsc 0; jest 113/0 |

### Lệch so với TASK
- 6.2: TASK chỉ cho bảng test; test do agent viết (10 test đúng tên/kỳ vọng trong bảng + kiểm tra đúng 1 lần SaveChanges, dùng Add không CreateAsync).
- Dự án có 2 bộ DTO trùng tên (`Application.DTOs.*` và `Application.Interfaces.Services.*`: XpAwardResult, StampUnlockResult, GamificationStatus, GamificationCheckinResult, TokenValidationResult…) — test dùng bộ của interface (F-027).

### Phát sinh ngoài dự kiến
- F-025, F-026, F-027 (xem FINDINGS). Cùng F-024, luồng check-in hiện **không chạy được cho bất kỳ ai** — cần một TASK sửa riêng, chờ người dùng quyết.

## TASK-13 — GamificationService → tầng Application — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: 2fca444e8ac622d20428da3055884ba5a0c7bbee
- **Commit liên quan**: 7a01903 — F-023 `DOTNET_WATCH_RESTART_ON_RUDE_EDIT=true` (người dùng duyệt)

### File đã sửa
- Application/Interfaces/Repositories/IGamificationProfileRepository.cs (tạo mới)
- Application/Interfaces/Repositories/ICheckpointRepository.cs (+ `GetNamesByIdsAsync`)
- Infrastructure/Repositories/CheckpointRepository.cs (triển khai; field `_db` đúng tên)
- Infrastructure/Repositories/GamificationProfileRepository.cs (tạo mới)
- Application/Services/GamificationService.cs (tạo mới — chuyển 1-1)
- Infrastructure/Services/GamificationService.cs (xoá)
- WebApi/Program.cs (+1 dòng DI)
- Application.Tests/Services/GamificationServiceTests.cs (tạo mới — nguyên văn 6.2)

### Verify
| Lệnh | Kết quả |
|---|---|
| Đối chiếu logic cũ ↔ mới (đọc từng method) | Khớp 1-1; chỉ khác tra tên checkpoint qua `GetNamesByIdsAsync` (cùng kết quả `Name`) |
| 6.1 build + file cũ đã xoá + grep EF/DbContext/Infrastructure trong service mới + Application.csproj | PASS — 0 error; không còn file cũ; cả 2 grep rỗng |
| 6.2 `GamificationServiceTests` (không cần DB) | PASS — 7/7 |
| 6.3 hồi quy API (`app-smoke -Set task13`) | PASS — traveler ẩn danh mới: status → check-in ×2 → status, chuẩn hoá thời gian/GUID; file kết quả code cũ (165140) và code mới (165305) **giống hệt** |
| 6.4 toàn bộ test | PASS — test **60/0** (+7); tsc 0; jest 113/0 |

### Lệch so với TASK
Không.

### Phát sinh ngoài dự kiến
- **F-024 (🔴)**: khi chụp mốc 6.3 trên **code cũ**, check-in đầu tiên của traveler mới trả 409 `ALREADY_COMPLETED` — lỗi có sẵn, refactor giữ nguyên (đúng yêu cầu 1-1). Xem FINDINGS.

## TASK-12 — CollectionsController bỏ DbContext — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: aa88cf6a135e6b57a50d339ae6c1044fbf751ba6

### File đã sửa
- backend/Application/Interfaces/Repositories/IProductRepository.cs (3.1)
- backend/Infrastructure/Repositories/ProductRepository.cs (3.2 — `GetCatalogAsync`, AsNoTracking)
- backend/Application/DTOs/Products/CollectionItemDto.cs (tạo mới)
- backend/WebApi/Controllers/CollectionsController.cs (ghi đè)

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 build + grep `ApplicationDbContext\|Infrastructure\.` trong controller | PASS — 0 error; rỗng |
| 6.2 so response trước/sau | PASS — chụp `/api/v1/collections` từ stack compose TRƯỚC khi sửa (5 sản phẩm, 3237 B), sau khi sửa + restart api: **giống hệt từng byte**. (Bản chạy trên Windows cổng 5099 chỉ khác CRLF/LF do `WriteIndented` dùng `Environment.NewLine`; sau chuẩn hoá cũng giống hệt) |
| 6.2 đúng 11 key | PASS — `id,title,vietnameseTitle,price,legacyPrice,region,material,image,desc,badge,productType` |
| 6.3 URL | PASS — `/api/v1/collections` 200; `/collections` 404 |
| 6.4 frontend | PASS — `npm run build` Compiled successfully; tsc 0; jest 113/0 |
| Hồi quy backend | PASS — test 53/0 |

### Lệch so với TASK
Không. Code thật khớp BEFORE của 3.1 (interface có thêm 2 method ở dưới, không ảnh hưởng).

### Phát sinh ngoài dự kiến
- F-023 (xem FINDINGS): `dotnet watch` trong container không tự restart khi gặp "rude edit".

## TASK-11 — frontend/Dockerfile.dev + sửa docker-compose — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner trên stack dev HIỆN TẠI (người dùng chọn)
- **Branch**: main
- **Commit**: 08ebc1f8e48b14d0465bd4e4cc4667fb2ee5f440
- **Commit liên quan**: 5c25afd — `DotNetEnv.Env.NoClobber().Load()` (người dùng duyệt, ngoài danh sách file TASK)

### File đã sửa
- frontend/Dockerfile.dev, frontend/.dockerignore (tạo mới)
- docker-compose.yml (3.3a–3.3d + các sửa ở mục Lệch)
- backend/WebApi/Program.cs (commit riêng 5c25afd)

### Verify (`app-smoke -Set task11`, chạy 5 lần tới khi xanh hết)
| Lệnh | Kết quả |
|---|---|
| 6.1 `docker compose config` | PASS — không còn cảnh báo `version`; chỉ còn `GROQ_API_KEYS`; có RUN_MIGRATIONS_ON_STARTUP / TRUSTED_PROXIES / DOLL_TOKEN_HMAC_SECRET / `target: dev` (không in config vì chứa secret) |
| 6.2 build + up | PASS — db/api/web đều `running/healthy` sau 31–41s; log api có "ViTale API started", không "No chat providers configured" |
| 6.3 `/health` + web | PASS — 200 / 200 |
| 6.4 hot-reload backend | PASS — `dotnet watch ⌚ File updated: ./WebApi/Controllers/HealthController.cs`, API vẫn 200 sau reload |
| 6.5 hot-reload frontend | PASS — HTML cập nhật sau 6s |
| Hồi quy | PASS — verify build 0 / test 53-0 / tsc 0 / jest 113-0; `task06` 19/19 |
| 6.6 dọn dẹp | **Không `down`** — stack dev để chạy (người dùng dùng stack hiện tại). HealthController.cs + page.tsx đã trả nguyên byte |

### Lệch so với TASK (theo thứ tự phát hiện)
1. BEFORE 3.3b lệch vì TASK-00 đã đổi `GROQ_API_KEYS` + thêm `MINIMAX_*` ⇒ giữ các dòng đó, chỉ thêm target/volumes/biến mới.
2. Thêm volume ẩn danh bin/obj cho **Domain, Application, Infrastructure** (TASK chỉ có WebApi) — obj/project.assets.json chứa đường dẫn tuyệt đối, build Linux sẽ ghi đè bản Windows.
3. **API crash** `Failed to connect to 127.0.0.1:5432`: bind mount `./backend` đưa `WebApi/.env` vào container, `DotNetEnv.Env.Load()` ghi đè `DB_CONNECTION_STRING` (Host=db) của compose. Sửa bằng `Env.NoClobber().Load()` — người dùng chọn.
4. Healthcheck web: `curl` không có trong `node:22-alpine` ⇒ `wget`; và `localhost` trong alpine ra `::1` trong khi Next dev nghe IPv4 ⇒ dùng `127.0.0.1`.
5. Hot-reload frontend: Next 16 dùng Turbopack, không đọc `WATCHPACK_POLLING`; thử `watchOptions.pollIntervalMs` vẫn không nhận thay đổi ⇒ chạy `next dev --webpack` trong container (đã gỡ thử nghiệm next.config.ts).

### Phát sinh ngoài dự kiến
- Máy ngủ qua đêm ⇒ runner dừng, quyền xoá của phiên bị reset ⇒ lần commit đầu để lại `.git/HEAD.lock` rỗng; đã xin lại quyền và xoá (commit 5c25afd vẫn toàn vẹn, `git fsck` sạch).
- Log web có nhiều dòng `watch error (... node_modules/src/...)` vô hại từ watcher.

## TASK-10 — Dockerfile: non-root, bỏ stage mồ côi, thêm stage dev — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: 573b72a64eec558aef62cc40a4c218d11c7e6807

### File đã sửa
- backend/Dockerfile (ghi đè theo TASK + sửa lệnh tạo user, xem Lệch)

### Verify (`app-smoke -Set task10`)
| Lệnh | Kết quả |
|---|---|
| 6.1 `docker build --target runtime` | PASS (lần đầu FAIL — xem Lệch) |
| 6.1 `docker build --target dev` | PASS |
| 6.2 `id` trong container | PASS — `uid=1001(appuser) gid=1001(appgroup)` |
| 6.3 ghi `/var/log/vitale` | PASS — WRITABLE |
| Thêm: image runtime không chứa `.env` / `*.db` | PASS — `find /` rỗng |
| 6.4 app trong container non-root (mạng `vitale_vitale_net`, cổng 5098) | PASS — log "ViTale API started", không `UnauthorizedAccessException`, `/health` 200; Serilog đã tạo `api-20260923.log` thuộc appuser |
| 6.5 không còn `AS migrations` | PASS |
| 6.6 dọn dẹp | PASS — container + 2 image đã xoá |
| `docker-compose.prod.yml` | vẫn `target: runtime` (không sửa) |

### Lệch so với TASK
- `addgroup`/`adduser` của TASK **không tồn tại** trong `mcr.microsoft.com/dotnet/aspnet:10.0` (Ubuntu 24.04) ⇒ build fail exit 127. Đổi sang `groupadd --system --gid 1001 appgroup && useradd --system --uid 1001 --gid appgroup --no-create-home --shell /usr/sbin/nologin appuser` — cùng uid/gid 1001.
- Stage `dev` chỉ build, chưa chạy `dotnet watch` — sẽ kiểm ở TASK-11 khi compose trỏ vào `target: dev`.

### Phát sinh ngoài dự kiến
- F-022 (xem FINDINGS).

## TASK-09 — Tách EF migration ra khỏi Startup — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: 1f781534d06e1b3e8844031b90c741048498c630

### File đã sửa
- backend/WebApi/Program.cs (3.1 — cờ `RUN_MIGRATIONS_ON_STARTUP`, fail-fast khi thiếu migration)
- scripts/migrate.ps1 (tạo mới — comment bỏ dấu, ASCII thuần như TASK yêu cầu)
- scripts/migrate.sh (tạo mới — git mode 100755)
- .env.example (3.4 — cuối khối DATABASE)

### Verify
Chạy `app-smoke -Set task09` trên **database tạm `vitale_t09`** trong container, xoá sau khi xong — **không** `docker compose down -v` và không hạ cấp DB dev như TASK viết.

| Lệnh | Kết quả |
|---|---|
| 6.1 build | PASS — 0 error |
| 6.2 Development, không đặt cờ, DB trống | PASS — log "RUN_MIGRATIONS_ON_STARTUP is enabled — applying…" → "Seed complete."; API lên; DB tạm có 17 migration + tài khoản dev |
| 6.3 Production + `false`, thiếu 1 migration | PASS — API **không** lên, process thoát; log FTL "Database schema is out of date. 1 migration(s) pending: 20260923185928_AddRefreshTokens…" |
| 6.3 khôi phục bằng `scripts/migrate.ps1` | PASS — "Applying migration '20260923185928_AddRefreshTokens'" → "Migrations applied successfully." |
| 6.3 Production + `false` sau khi migrate | PASS — "Database schema is up to date (17 migrations applied)." API lên |
| 6.4 `migrate.ps1 -ListPending` (DB dev, chỉ đọc) | PASS — dòng cuối AddRefreshTokens, không có (Pending) |
| 6.4 `migrate.ps1 -DryRun` | PASS — sinh `backend/migration-preview.sql` có refresh_tokens, "Nothing was changed"; file đã xoá |
| Hồi quy | PASS — verify build 0 / test 53-0 / tsc 0 / jest 113-0; `task02` 2/2 (dev vẫn tự migrate + seed); `ef-list` DB dev không đổi |

### Lệch so với TASK
- Kiểm chứng trên DB tạm thay vì xoá volume / hạ cấp DB dev (tránh mất dữ liệu dev). Chuỗi kết nối DB tạm truyền bằng tham số dòng lệnh `--DB_CONNECTION_STRING=…` (ưu tiên cao nhất trong IConfiguration), `.env` vẫn nạp bình thường; hạ cấp bằng xoá bảng `refresh_tokens` + dòng history của migration cuối (chỉ trên DB tạm).
- migrate.ps1: comment bỏ dấu tiếng Việt (đúng cảnh báo trong TASK).

### Phát sinh ngoài dự kiến
- F-021 (xem FINDINGS): docker-compose.prod.yml chạy `Production` ⇒ giờ API **sẽ không khởi động** nếu quy trình deploy chưa có bước migrate.

## TASK-08 — ForwardedHeaders + RateLimiter built-in — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: b8bea2fb52cefc5c7d0bd0acd3b6b065b423b3ee

### File đã sửa
- backend/WebApi/Program.cs (3.1–3.4)
- backend/WebApi/Middleware/RateLimitingMiddleware.cs (xoá — 3.5)
- .env.example (3.6 — `TRUSTED_PROXIES=` sau khối CORS)

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 build + file cũ đã xoá | PASS — 0 error; không còn cảnh báo ASPDEPR005 |
| 6.2 login sai ×8 | PASS — `401,401,401,401,401,429,429,429` |
| 6.3 đổi `X-Forwarded-For` mỗi lần (TRUSTED_PROXIES trống) | PASS — vẫn 429 từ lần 6 (**lần chạy đầu FAIL**, xem Lệch) |
| 6.4 định dạng 429 | PASS — `Retry-After: 60`; body `{"error":"Rate limit exceeded, please try again in 60 seconds","errorCode":"RATE_LIMIT_EXCEEDED","retryAfterSeconds":60}` |
| 6.5 20 request song song | PASS — 429=15, 401=5 (chạy 2 lần) |
| 6.6 TRUSTED_PROXIES=127.0.0.1,::1 | PASS — 8 IP giả khác nhau ⇒ cả 8 đều 401; cùng 1 IP giả ⇒ 429 từ lần 6; log "trusting 2 proxy entries". Sau test biến tự trả về trống (chỉ đặt trong process test) |
| Hồi quy | PASS — `verify.ps1` build 0 / test 53-0 / tsc 0 / jest 113-0; `app-smoke task06` 19/19; `task02` 2/2 |

Công cụ: `app-smoke -Set task08` và `-Set task08trusted` (HttpClient gửi thẳng `127.0.0.1`).

### Lệch so với TASK
1. **Lỗ hổng trong thiết kế của TASK (đã sửa)**: Bước 3.2 xoá `KnownProxies` + `KnownNetworks` rồi để trống khi không có TRUSTED_PROXIES. Khi **cả hai rỗng**, `ForwardedHeadersMiddleware` bỏ qua bước kiểm tra proxy và tin **mọi** `X-Forwarded-For` ⇒ lần chạy đầu 6.3 trả `401×8` (né được limit). Sửa: không có proxy hợp lệ ⇒ `options.ForwardedHeaders = ForwardedHeaders.None`. Thêm cảnh báo khi entry TRUSTED_PROXIES không parse được (tránh trường hợp khai báo sai ⇒ danh sách rỗng ⇒ tin tất cả).
2. .NET 10 đánh dấu obsolete `KnownNetworks` + `HttpOverrides.IPNetwork` (ASPDEPR005) ⇒ dùng `KnownIPNetworks` + `System.Net.IPNetwork`.
3. Bảng luật: giữ đúng theo TASK (TASK đã thêm `/api/v1/auth/refresh` 30/phút theo IP — mới so với middleware cũ).

### Phát sinh ngoài dự kiến
- Lần chạy 6.5 thứ hai lọt 6: script gọi `localhost` ⇒ kết nối song song đi cả IPv4 lẫn IPv6 ⇒ 2 partition. Sửa script dùng `127.0.0.1`; không phải lỗi limiter.
- F-019, F-020 (xem FINDINGS). Nợ kỹ thuật F-003 (bộ đếm trong RAM từng instance) vẫn đúng với limiter mới.

## TASK-07 — Frontend: bỏ JWT khỏi localStorage + auto-refresh khi 401 — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork) + người dùng kiểm tra trên Chrome
- **Branch**: main
- **Commit**: 67ba4d7dc40938286b4812f95933dad3aac8c2da

### Quyết định trước khi làm
Commit 663cf9d cố ý lưu JWT ở localStorage để chạy khác domain (Vercel ↔ Render). Người dùng cho biết sẽ deploy bằng **tên miền riêng** trên Google Cloud ⇒ chọn cookie-only đúng như TASK. Khuyến nghị deploy: `app.<domain>` + `api.<domain>` (cùng site) hoặc một reverse proxy chung origin ⇒ cookie là first-party, chạy cả Safari.

### File đã sửa
- frontend/src/lib/api.ts (3.1 — `refreshSession` được **export**)
- frontend/src/context/AuthContext.tsx (3.2 — ghi đè; refresh lúc tải profile dùng chung `refreshSession`)
- frontend/src/components/Canvas.tsx (3.3a–3.3e)
- frontend/src/app/layout.tsx (script dọn `vitale_jwt` cũ — mục 4 của TASK)

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 `tsc --noEmit` | PASS — 0 error |
| 6.1 grep `localStorage.*vitale_jwt` | PASS — chỉ còn `removeItem` trong layout.tsx |
| 6.1 `npm run build` | PASS — Compiled successfully |
| 6.1 `npm test` | PASS — 113 passed / 0 failed (2 suite "failed to run" có từ trước — F-018) |
| 6.2 bước 1–3 (Chrome thật, người dùng) | PASS — Local Storage không có `vitale_jwt`; cookie `vitale_jwt` HttpOnly ✓, Path `/`, SameSite Lax |
| 6.2 bước 4 (không gửi Authorization) | PASS — jest mô phỏng: mọi request `credentials: 'include'`, không header Authorization, không đọc `vitale_jwt` dù localStorage còn token cũ |
| 6.2 bước 5 auto-refresh | PASS — jest: 401 → `/auth/refresh` → gọi lại → 200; người dùng: vào Hộ chiếu AI + Profile bình thường |
| 6.2 bước 6 chống refresh song song | PASS — jest: 5 request 401 đồng thời + `refreshSession()` của AuthContext ⇒ **đúng 1** `POST /auth/refresh` |
| 6.2 bước 7 logout | PASS — kiểm ở TASK-06 B5 (Set-Cookie xoá đúng Path + revoke DB) |
| Thêm | PASS — refresh thất bại ⇒ ném `ApiError`, không lặp; chính `/auth/refresh` 401 ⇒ không tự refresh |

Test jest mô phỏng là file tạm (`src/lib/__tests__/tmpAuthRefresh.test.ts`), đã xoá sau khi chạy.

### Lệch so với TASK
- `refreshSession` được export và AuthContext dùng chung, thay cho `fetch('/auth/refresh')` riêng trong AuthContext — để lúc tải trang không có 2 refresh song song (bẫy nguy hiểm nhất TASK nêu; xem F-016).
- 6.2 không làm trọn trong DevTools: khung Browser tích hợp chặn request chéo cổng (ERR_BLOCKED_BY_CLIENT), Chrome chưa nối extension. Người dùng kiểm bước 1–3 + đăng nhập/Hộ chiếu/Profile trên Chrome thật; bước 4–6 kiểm bằng jest mô phỏng; bước 7 dựa TASK-06.

### Phát sinh ngoài dự kiến
- F-017 (token admin vẫn ở localStorage), F-018 (2 jest suite lỗi sẵn + verify.ps1 bỏ qua dòng Test Suites).
- `frontend/src/lib/api/auth.ts` không được import ở đâu, gọi sai đường dẫn `/api/auth/*` (thiếu `/v1`) và dùng header Bearer — code chết, để TASK-23 dọn.

## TASK-06 — AuthController: cấp / xoay vòng / thu hồi refresh token — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: c272d2983b67da0445d69c5a5a3cb6067c6ddbae

### File đã sửa
- backend/WebApi/Controllers/AuthController.cs (Bước 3.0–3.8, exact replace; action `RefreshToken()` → `Refresh()`, route giữ nguyên)

### Verify
| Lệnh | Kết quả |
|---|---|
| 6.1 build | PASS — 0 error |
| 6.1 `SetAuthCookies` / `ValidateExpiredJwt` trong AuthController | PASS — rỗng cả hai |
| 6.2 B1 login | PASS — 200; `vitale_jwt` Path=/ ; `vitale_refresh_token` Path=/api/v1/auth, httponly, samesite=lax |
| 6.2 B2 refresh #1 | PASS — 200, refresh token mới ≠ cũ; access token mới dùng được (`/auth/profile` isRegistered=true) |
| 6.2 B3 refresh #2 | PASS — 200 |
| 6.2 B4 token reuse | PASS — xoay vòng 200; gửi lại token cũ → 401 "Session revoked for security reasons"; token mới cũng 401 |
| 6.2 B5 logout | PASS — 200, Set-Cookie xoá refresh (expires 1970, Path=/api/v1/auth); token trước logout → 401 |
| 6.2 B6 không cookie | PASS — 401 `UNAUTHORIZED`, không 500 |
| B7 (thêm, cho Bước 3.8) đổi mật khẩu | PASS — thiết bị vừa đổi vẫn refresh được (200); phiên trên thiết bị khác → 401; mật khẩu dev đã trả về `DevPass123!` |
| 6.3 DB | PASS — mỗi refresh 1 dòng mới; dòng cũ revoked + has_successor (4 dòng); token_hash 64 hex in hoa; không trùng; **không** dòng nào chứa giá trị cookie thô |
| 6.4 `verify.ps1` | PASS — build 0; test 53/0; tsc 0; jest 113/0 |

Công cụ: `.\scripts\app-smoke.ps1 -Set task06` (HttpClient quản lý cookie thủ công để đọc từng Set-Cookie).

### Lệch so với TASK
Không. Code thật khớp mọi đoạn BEFORE (chỉ lệch +1 dòng do `using Domain.Exceptions;` ở TASK-02). Thêm B7 để kiểm Bước 3.8 vì kịch bản 6.2 không có.

### Phát sinh ngoài dự kiến
- Lần chạy đầu B7 fail vì script đăng nhập 6 lần, vượt giới hạn `/auth/login` 5 lần/60s → 429 → bước trả mật khẩu thất bại, mật khẩu dev tạm thời là mật khẩu tạm. Đã khôi phục ngay bằng `app-smoke -Set restorepw` và sửa script (tổng 5 lần login). Không phải lỗi code.
- F-015, F-016 (xem FINDINGS).
- Ghi chú cho TASK-07: frontend có 2 chỗ gọi refresh — `src/lib/api/auth.ts:100` gọi `/api/auth/refresh` (thiếu `/v1`?) và `src/lib/api.ts:50` gọi `/auth/refresh`.

## TASK-05 — Entity RefreshToken + port + adapter + migration — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: 7a73c5fc7e9f0978de93311447a9dda36b647b24
- **Commit liên quan trước đó**: f6ef709 — F-014: 7 test hạn sử dụng JWT (người dùng duyệt)

### File đã sửa
- backend/Domain/Entities/RefreshToken.cs (tạo mới — nguyên văn)
- backend/Application/Interfaces/Repositories/IRefreshTokenRepository.cs (tạo mới — nguyên văn)
- backend/Infrastructure/Repositories/RefreshTokenRepository.cs (tạo mới — nguyên văn)
- backend/Infrastructure/Persistence/ApplicationDbContext.cs (3.4 DbSet + 3.5 cấu hình)
- backend/WebApi/Program.cs (3.6 — 1 dòng DI)
- backend/Infrastructure/Migrations/20260923185928_AddRefreshTokens(.Designer).cs + ModelSnapshot (sinh bằng `dotnet ef migrations add`, không sửa tay)
- backend/Domain.Tests/Entities/RefreshTokenTests.cs (tạo mới — nguyên văn 6.4)

### Verify
| Lệnh | Kết quả |
|---|---|
| Tiền kiểm: `has-pending-model-changes` trước khi sửa | PASS — snapshot khớp model; mọi migration cũ đã Applied |
| 3.7 đọc migration | PASS — CreateTable 8 cột; 3 CreateIndex (`token_hash` unique); FK `travelers` Cascade (nằm trong CreateTable); không Drop/Alter bảng khác; snapshot diff chỉ +62 dòng, 0 dòng xoá |
| 3.8 `ef database update` | PASS — Applying migration '20260923185928_AddRefreshTokens' |
| 6.1 `ef migrations list` | PASS — dòng cuối AddRefreshTokens |
| 6.2 `\d refresh_tokens` | PASS — đúng 8 cột, `token_hash varchar(64) not null`, 3 index (token_hash UNIQUE), FK ON DELETE CASCADE, không có is_active/is_revoked/is_expired |
| 6.3 snapshot khớp DB | PASS — `has-pending-model-changes`: "No changes" (thay cho migration `__TempCheck`) |
| 6.4 `RefreshTokenTests` | PASS — 6/6 |
| 6.5 `verify.ps1` | PASS — build 0 error; test **53 passed / 0 failed**; tsc 0; jest 113/0 |
| Khởi động app (DI mới) | PASS — `app-smoke task02` app lên sau 6s, 2 probe PASS |

### Lệch so với TASK
- 6.3 dùng `dotnet ef migrations has-pending-model-changes` thay vì sinh rồi xoá migration `__TempCheck` — cùng mục đích, không tạo file tạm.

### Phát sinh ngoài dự kiến
Không.

## TASK-04 — JwtAuthService: ValidateJwt nghiêm ngặt + ValidateExpiredJwt — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: f5f3243466de12d1e7038e1e21eb1f5936f416ed

### File đã sửa
- backend/Domain/Common/Constants.cs (ghi đè — theo TASK)
- backend/Application/Interfaces/Services/IAuthenticationService.cs (ghi đè — theo TASK)
- backend/Infrastructure/Services/JwtAuthService.cs (3.3a–3.3d, exact replace)
- backend/Domain.Tests/Services/JwtAuthServiceTests.cs (tạo mới — nguyên văn 6.2)

### Verify
| Lệnh | Kết quả |
|---|---|
| `verify.ps1` | PASS — build 0 error; test **40 passed / 0 failed** (+5 test mới); tsc 0; jest 113/0 |
| 6.1 `RefreshWindowDays` trong JwtAuthService | PASS — rỗng |
| 6.1 `ValidateExpiredJwt` trong AdminAuthFilter | PASS — rỗng (AdminAuthFilter vẫn dùng `ValidateJwt`) |
| 6.2 `JwtAuthServiceTests` | PASS — 5/5 |
| 6.3 (thay bằng test tạm, đã xoá) | PASS 8/8: access token `exp−nbf = 900s`; admin `= 86400s`; token hết hạn 5 phút → `ValidateJwt` null, `ValidateExpiredJwt` đọc đúng Id; token hết hạn 1 ngày (trước đây lọt qua cửa sổ 30 ngày) → null; hết hạn 30s (trong ClockSkew 1 phút) → vẫn hợp lệ; sai secret → null ở cả hai method; HS512 → null (ValidAlgorithms); thiếu `tid` → null, không ném lỗi |

### Lệch so với TASK
- 6.3: không dán token lên jwt.io (không đưa token ra dịch vụ ngoài) và không sửa tạm `Constants = -1`. Thay bằng test tạm sinh token hết hạn ký cùng secret — kiểm được nhiều trường hợp hơn, không đụng code sản phẩm.
- Commit message thêm 1 dòng nhắc tới JwtAuthServiceTests.

### Phát sinh ngoài dự kiến
- Đúng như TASK cảnh báo: `/auth/refresh` hiện còn gọi `ValidateJwt` nên sẽ không gia hạn được token đã hết hạn cho tới TASK-06.
- Đề xuất (F-014): đưa các ca "token hết hạn bị từ chối / ValidateExpiredJwt đọc được / sai alg" vào test chính thức — hiện 5 test của TASK không có ca nào kiểm chứng chính điều TASK-04 sửa (hạn sử dụng).

## TASK-03 — Sửa 2 unit test sai contract + 1 assert vô nghĩa — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: f4bca3caf6c22d55db2eca4f819f106794e7523d

### File đã sửa
- backend/Application.Tests/Services/ChatProviderChainTests.cs (Bước 3.1–3.3, đúng nguyên văn)
- backend/Application.Tests/Services/ChatPromptBuilderTests.cs (Bước 3.4 — **đã đổi cách assert**, xem dưới)

### Verify
| Lệnh | Kết quả |
|---|---|
| `verify.ps1` | PASS — build 0 error; **test 35 passed / 0 failed**; tsc 0; jest 113/0 |
| `dotnet test --filter ChatProviderChainTests\|ChatPromptBuilderTests` | PASS — 11 passed, 0 failed |
| Mutation check: tạm đảo `SafetyRails + checkpointSection` trong ChatPromptBuilder | Test mới FAIL đúng như mong đợi → assert có giá trị; file đã khôi phục (SHA1 khớp) |

### Lệch so với TASK
- Bước 3.4: assert "safety rails trong 30% cuối" do TASK viết sẵn **FAIL trên code đúng** (2100/3009 = 69,8%) vì khối SafetyRails dài ~950 ký tự ≈ 32% prompt. Không nới ngưỡng. Người dùng chọn thay bằng assert cấu trúc: bật đủ KB + GPS + checkpoint, khẳng định `=== SAFETY RAILS` là header `=== ... ===` cuối cùng và mọi section khác có mặt + đứng trước. Ghi ở F-013.
- Commit message sửa dòng mô tả assert cho đúng thực tế.

### Phát sinh ngoài dự kiến
- Trong lúc mutation check, khôi phục file bằng `cp -p` giữ mtime cũ ⇒ build incremental dùng lại DLL đột biến ⇒ 1 lần verify báo fail giả. Đã `touch` lại file và verify lại PASS. (Bài học: khôi phục file sau khi build phải cập nhật mtime.)
- Mốc `_baseline.json` cập nhật: 35 passed / 0 failed.

## TASK-02 — Hợp nhất Exception types — ✅

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork), verify qua agent-runner
- **Branch**: main
- **Commit**: 6d0d5cf5c7e182e086ab0700e9524fe4b26672a9

### File đã sửa
- backend/WebApi/Middleware/ExceptionHandlingMiddleware.cs (xoá dòng 88–102)
- backend/Domain/Exceptions/RateLimitExceededException.cs (thêm `$`)
- backend/WebApi/Controllers/BaseController.cs (1 dòng)
- backend/WebApi/Controllers/AuthController.cs, ChatController.cs, GamificationController.cs (+1 `using` mỗi file)

### Verify
| Lệnh | Kết quả |
|---|---|
| `verify.ps1` (so baseline) | PASS — build 0 error; test 33 passed / 2 failed (mốc 8); tsc 0; jest 113/0 |
| 6.2 class trùng tên trong middleware | PASS — rỗng |
| 6.2 `WebApi.Middleware.*Exception` trong WebApi | PASS — rỗng |
| 6.3 `POST /chat/message {"message":""}` | PASS — 400 `VALIDATION_ERROR` (`app-smoke task02`, cổng 5099) |
| 6.3 `POST /auth/refresh` không cookie | PASS — 401 `UNAUTHORIZED` |
| 6.4 `new RateLimitExceededException(60).Message` | PASS — "Rate limit exceeded, retry in 60s" (test tạm trong Domain.Tests, đã xoá) |

### Lệch so với TASK
Không. Code thật khớp 100% các đoạn BEFORE. Đã grep toàn backend: chỉ 4 file WebApi dùng các exception này, đúng danh sách TASK.

### Phát sinh ngoài dự kiến
- Test backend fail giảm 8 → 2 **không phải nhờ TASK-02**: 6 test `HanoiKnowledgeServiceTests` pass vì người dùng đã bật Docker (Postgres localhost:5432). 2 test còn lại là `ChatProviderChainTests` (→ TASK-03).
- Mốc `_baseline.json` được cập nhật thành 33 passed / 2 failed (Docker bật) để cổng hồi quy chặt hơn: từ giờ nếu Hanoi test hỏng lại, verify sẽ báo.
- Container `vitale_api` (image 2 tháng trước) đang giữ cổng 5000 ⇒ `app-smoke` chạy app từ source ở cổng 5099.

## TASK-00 — Sửa MiniMax provider — ✅ (tĩnh) / ⏸️ runtime 6.2–6.4 chờ key mới

- **Ngày**: 2026-09-24
- **Người/agent làm**: Claude (Cowork) — code áp dụng lại sau F-008, verify qua agent-runner
- **Branch**: main (người dùng chọn làm tất cả trên main, mỗi TASK 1 commit)
- **Commit**: 6b3923461abef2299eaff985707af2ceaa9dbcac
- **Commit tooling trước đó**: 5b892b7 (docs/fix-plan, scripts, AGENTS.md, .claude/commands + settings)

### File đã sửa
- backend/Infrastructure/Services/Providers/MiniMaxChatProvider.cs (sửa)
- backend/Infrastructure/Services/ChatProviderChainBuilder.cs (sửa)
- docker-compose.yml (sửa)
- .env.example (sửa)

### Verify
| Lệnh | Kết quả |
|---|---|
| `verify.ps1` (so baseline) | PASS — build 0 error; test 27 passed / 8 failed (= mốc); tsc 0; jest 113/0 |
| 6.1 `Select-String 'PostAsync\("v1/'` | PASS — rỗng |
| 6.1 `Select-String "minimax.chat\|MiniMax-Text-01"` (builder) | PASS — rỗng |
| 6.2 `test-minimax.ps1` / `-AllRegions` | ⏸️ HTTP 401 `invalid api key (2049)` ở CẢ Global lẫn China → lỗi key (F-012), không phải code |
| 6.3 / 6.4 `app-smoke.ps1` | ⏸️ chưa chạy — theo 6.2 "fail thì đừng chạy app"; Docker Desktop cũng chưa bật |
| 6.5 phân loại lỗi HTTP | PASS bằng đọc code — provider ném `HttpRequestException(..., response.StatusCode)`; `ChatProviderChain.IsRetryable` chỉ retry khi `StatusCode is null` ⇒ 401/404/429 là non-retryable. Không sửa `.env` để thử |
| 6.6 docker-compose | PASS (tĩnh) — đủ 4 biến `MINIMAX_*` + `GROQ_API_KEYS` trong docker-compose.yml; `docker compose config` chưa chạy vì Docker tắt |

### Lệch so với TASK
Không. Diff khớp đúng Bước 3.1, 3.1b, 3.2, 3.3, 3.5, 3.6. Bước 3.4 (tools) không làm — đúng như TASK (chỉ khi bật tool calling).

### Phát sinh ngoài dự kiến
- F-010 (verify.ps1 gọi nhầm `npx Exe` → tsc chưa từng chạy) — đã sửa trong commit tooling.
- F-011 (tài liệu chứa nguyên văn secret cũ) — đã che trước khi commit.
- F-012 (key MiniMax trong backend\WebApi\.env không hợp lệ ở cả hai vùng) — cần người dùng tạo key mới.
- `backend\WebApi\.env` vẫn còn `GROQ_API_KEYS` ⇒ Groq được thử trước (F-007) — người dùng cần comment 3 dòng `GROQ_*`.

### Việc còn treo
Khi có key mới: runner `test-minimax` → `app-smoke`. PASS thì đổi dòng tiêu đề mục này thành ✅.
