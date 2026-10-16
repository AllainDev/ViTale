# PROGRESS — v4

## Mẫu (thêm một mục cho mỗi task, mới nhất ở TRÊN)
```markdown
## TASK-V4-xx — <tên> — ✅ / ⏸️ / ❌
- Ngày:
- Commit: <hash> (nhiều commit thì ghi đủ)
- File đã sửa / tạo / xoá:
- Kiểm chứng: (bảng lệnh | kết quả thật)
- Lệch so với task + lý do:
- FINDINGS mới:
- Việc chủ dự án phải làm tay:
- Effort đề xuất cho task kế tiếp:
```

| Task | Trạng thái | Commit |
|---|---|---|
| V4-00 | ✅ đã commit (chưa push) — chủ dự án đặt secret mục G rồi push + Run workflow | `01fbf61` |
| V4-01 | ✅ | `ae49659` |
| V4-02 | ✅ | `067db65` |
| V4-03 | ✅ | `5797de5` |
| V4-04 | ✅ | `7951a78` |
| V4-05 | ✅ | `7efe46f` |
| V4-06 | ✅ | `fb9e77f` |
| V4-07 | ✅ | `99bd8e7`, `94e7d31` |
| V4-08 | ✅ | `145c742` |
| V4-09 | ⏸ commit 1 xong; commit 2 (URL workflow) chờ chủ dự án làm xong bước tay 5 | xem mục dưới |
| V4-10 | ✅ | `feed3f4` |
| V4-11 | ✅ | `d7ffae8` |
| V4-12 | ✅ (chờ chủ dự án xem ảnh so sánh trước khi deploy) | `85d1d17` |
| V4-13 | ✅ | `3f99bb9` |
| V4-14 | ✅ | `3c7bb3e` |
| V4-15 | ✅ code + test (chờ kiểm sandbox) | `18ee0d9` |
| V4-16 | ✅ code + test (chờ thử SePay Test mode) | `406b995` |
| V4-17 | ✅ | `6f7fe07` |
| V4-18 | ✅ code + test (chờ duyệt tay mobile/PC) | `0ee653e` |
| V4-19 | ✅ đã thay vào site (chờ duyệt video) | `4568e9e` |
| V4-20 | ✅ code + test (chờ Manager thử sandbox) | `e39db12` |
| V4-21 | ✅ (chờ duyệt văn bản) | `12ec962` |
| V4-22 | 🟡 phần agent xong ở nhánh `v4-22-sitemap` (chờ bước tay bật bán thật) | `00efcf9` (nhánh) |
| V4-23 | ✅ (chờ kiểm dữ liệu email + migration) | `b9680cb` |
| V4-24 | ✅ 5 commit (chờ duyệt bảng Bước 0) | `a93ac71` … `7164951` |
| V4-25 | ✅ (chờ deploy + thử tay) | `96f615b` |
| V4-26 | ✅ (chờ migration + deploy BE) | `b8fe940` |
| V4-27 | ✅ (chờ duyệt Bước 0 + deploy) | `d7aaa15` |
| V4-28 | ✅ phần agent (⏸️ dòng cần production) | `11ace25` |
| Sau V4-28 (16/10) | ✅ sửa FINDINGS V4-004, 010, 011, 012 + hướng dẫn deploy | xem mục dưới |
| Deploy V4 (17/10) | 🟡 Phần 1–2 xong: frontend + backend V4 + 5 migration đã lên production; Phần 3–4 chờ | xem mục dưới |

> Từ 15/10 (sau V4-07) chủ dự án cho chạy liền các task, không dừng hỏi; lệch kế hoạch ghi ở từng mục và báo 1 lần ở cuối. Bước cần tay chủ dự án ⇒ làm phần còn lại, ghi ở "Việc chủ dự án phải làm tay".

## Deploy V4 lên production (theo `HUONG-DAN-DEPLOY-V4.md`) — 🟡 Phần 1–2 xong (17/10)
- Ngày: 2026-10-17 (giờ trong log Cloud Run theo UTC: 16/10 18:30–19:00Z)
- Phần 1 (chủ dự án): sao lưu Neon `truoc-v4-1710`; email trùng = 0; Cloud Run có `HEALTH_SNAPSHOT_SECRET`, `PROXY_SHARED_SECRETS` (64 ký tự) ⇒ bản `vitale-api-00014-h8s` (code cũ + bí mật — **bản để quay lại**); GitHub secret; bí mật Worker (`API_ORIGIN`, `PROXY_SECRET`) — dashboard báo "Variables cannot be added to a Worker that only has static assets" cho tới khi Worker có code ⇒ đặt lại sau 2.2.
- 2.1–2.3: Deploy command `npx wrangler deploy`; push `34e50b3..0aa4a5e`; `version.json` = `0aa4a5e`; `/vi` 200 + header bảo mật; `nangtam.v2.glb` 200, cache 30 ngày; mp3 tĩnh 200; JS vẫn gọi `https://api.vitale.com.vn/api/v1`.
- 2.4: `gcloud run deploy vitale-api --source backend` (+ `RUN_MIGRATIONS_ON_STARTUP=true`, `HEALTH_CLOUD_RUN_MEMORY_GIB=1`, `HEALTH_CLOUD_RUN_MAX_INSTANCES=1`) ⇒ `vitale-api-00015-8cr`: migrate + seed trong 3 giây; bỏ cờ ⇒ `vitale-api-00016-6ks`: "Database schema is up to date (34 migrations applied)" = đủ 34 migration trong repo.
- 2.5: `/health` 200; `/collections` không `set-cookie`, HSTS 86400, `br`; `POST /chat/tts` chưa đăng nhập ⇒ 401 `TTS_LOGIN_REQUIRED`; `/chat/quota` có `premiumLimit` 30; không có 5xx.
- Proxy: `vitale.com.vn/api/v1/{health,collections,chat/quota}` 200 (`br` qua proxy); bí mật proxy khớp (qua proxy `redirect_uri` OAuth = `vitale.com.vn`, gọi thẳng = `api.vitale.com.vn`).
- 2.6: workflow health-snapshot ⇒ `POST /internal/health/snapshot` 200, job dọn V4 chạy (0 dòng cần xoá). Ô Cloud Run trên trang Sức khoẻ lỗi 403 Cloud Monitoring — service account chưa có `roles/monitoring.viewer` (V3-21 §2, tuỳ chọn).
- 2.7: chủ dự án thử tay 12 mục — OK. Log `00016-6ks`: 1 dòng ERR kết nối Neon lúc 18:44:52Z ở job nền (không gắn request, không lỗi nào theo sau — EF tự thử lại); 2 lượt 403 `GET /chat/sessions/{id}/messages` ⇒ FINDINGS V4-013 (đã sửa `98c41c0`, lên web cùng lần push kế tiếp).
- Còn: Phần 3 (proxy), Phần 4 (thanh toán), Phần 5 (câu hỏi), Phần 6 (lịch).

## Sau V4-28 — sửa FINDINGS V4-004, V4-010, V4-011, V4-012 + hướng dẫn deploy — ✅ (16/10)
- Ngày: 2026-10-16 (chủ dự án: "còn làm được gì thì làm nốt, rồi hướng dẫn chi tiết từng bước")
- Commit: `21aab88` V4-004 · `37c8df7` V4-011 · `045458a` bỏ 2 cảnh báo biên dịch trong test V4-08 / V4-10 · `90832c3` V4-012 + V4-010 + FINDINGS + PROGRESS + LESSONS L-020, L-021 · `4ca5dca` `.gcloudignore` (17/10) · `docs(v4): …` hướng dẫn deploy (commit này). Commit V4-28: `11ace25`
- File: **V4-004** `ChatController.cs` (`/chat/quota` + `premiumLimit`), `ChatLimitsTests.cs`, `ChatContext.tsx`, `lib/api/quota.ts`, `QuotaExhaustedModal.tsx` (+ test), `Canvas.tsx` (chú thích), `locales/en.ts`, `locales/vi.ts` · **V4-011** `SmtpEmailService.cs` · **V4-010 / V4-012** `playwright.config.ts` (1 worker khi tự dựng dev server), TẠO `e2e/global-setup.ts` (mở trước 5 trang), `e2e/chat-lock.spec.ts`, `e2e/anonymous.spec.ts` · test `CookieFlagsTests.cs`, `JobsProbeTests.cs` · `docs/v4/FINDINGS.md`, `docs/LESSONS.md`
- Kiểm chứng: `npx jest QuotaExhaustedModal` | 6/6 · `npx playwright test anonymous chat-lock --repeat-each=3` (server nóng) | 21/21 · cùng 2 file từ `.next` trống | 7/7 · cả bộ chromium | 55 PASS / 5 FAIL (đúng 5 test cần backend; trước: 51 / 9) · 5 test đó với backend local | 4 PASS (`showcase` ×2, `passport-book` ×2 gồm cả test khách) / 3 FAIL — fail y hệt trên frontend `34e50b3` ⇒ có từ trước V4 (FINDINGS V4-012) · `verify.ps1` | PASS (699 backend, 562 jest, 0 tsc) — lượt đầu 327 test backend "fail" giả vì Docker Desktop chưa chạy (L-020)
- Diễn tập migration: backend local (Development) áp lên DB dev đang ở `AddKbAliasKeywords`: `AddAccountAvatar` → `AddTtsChars` → `AddEmailSendLog` → `AddPayments` → `NormalizeAccountEmails` → `HashAccountTokens` | áp đủ 6, `Seed complete`, `/health` healthy. (DB dev chỉ có 1 tài khoản đã chuẩn hoá ⇒ 2 migration dữ liệu chạy trên 0 dòng; phần dữ liệu đã có test tích hợp chạy đúng câu SQL thật.)
- Đọc cấu hình Cloud Run (chỉ tên biến + vài giá trị không bí mật, KHÔNG in giá trị secret): `max-instances=1` ✅; **chưa có** `HEALTH_SNAPSHOT_SECRET` (⇒ endpoint snapshot luôn 401 ⇒ từ V4-10 job dọn dữ liệu chỉ chạy qua snapshot — bắt buộc đặt trước/khi deploy); chưa có biến proxy (`PROXY_SHARED_SECRETS`, `REQUIRE_PROXY_SECRET`, `OAUTH_CALLBACK_UNDER_API`); không có `COOKIE_DOMAIN`, `CHAT_MEMBER_DAILY_LIMIT` (mặc định code mới = 3 — đúng ý chủ dự án); IP khách lấy từ `X-Forwarded-For` (V3-03) — không cần `TRUSTED_PROXIES`.
- 17/10 — gói deploy backend: `gcloud meta list-files-for-upload backend` | 2.434 file, gồm `bin/`, `obj/`, project test và `appsettings.Development.json` (bí mật dev); `.dockerignore` không loại file này ⇒ nó nằm trong image production. Thêm `backend/.gcloudignore` + dòng `**/appsettings.Development.json` vào `.dockerignore` ⇒ 461 file · `docker build --target runtime backend` | PASS · `docker export … | tar -t` | chỉ còn `app/appsettings.json`. 13 zip nguồn cũ trong bucket `run-sources-vitale-prod-510701-asia-southeast1` ⇒ hướng dẫn Phần 6 (tuỳ chọn xoá). Chưa có `CF_ANALYTICS_TOKEN` / `CF_ACCOUNT_ID` ⇒ ô "Proxy Cloudflare" hiện "chưa đo" (tuỳ chọn, V3-21 §4).
- Lệch / quyết định mặc định:
  - Hướng dẫn deploy đặt V4-09 commit 2 (URL workflow sức khoẻ) **trước** bước khoá cửa sau — ngược TASK-V4-09 §7 — để workflow không đỏ trong lúc chuyển (proxy giữ nguyên header `X-Health-Secret`).
  - V4-004: số lấy từ API (`premiumLimit`); trong vài phút giữa deploy FE và BE (backend cũ chưa có trường này) màn hết lượt dùng câu chung, không hứa con số.
  - V4-011: chỉ đổi đúng loại "Account help"; các tên loại phiếu khác còn lệch giữa form / Hồ sơ / thư — ghi FINDINGS, chờ chủ dự án chọn chữ.
  - V4-012 `anonymous:14`: đổi mock cho giống máy chủ thật và kiểm "cache chỉ rỗng hoặc là quota khách" (app luôn lấy lại quota khi tải trang) — vẫn chặn được việc quota tài khoản cũ còn lại sau đăng xuất.
  - Không sửa 3 test e2e cũ còn fail (có từ trước V4, cần điều tra luồng dữ liệu trang) và V4-005 (WebKit), V4-006 (đổi tên cột cần migration), V4-008 (chờ quyết định), V4-002 (chờ 30 ngày).
  - Diễn tập "dữ liệu email chữ hoa + token cũ" trên DB dev bị chặn bởi kiểm tra quyền của chế độ tự động ⇒ bỏ, dựa vào test tích hợp.
- Bài học mới: L-020 (verify khi Docker chưa chạy), L-021 (Playwright song song dù FINDINGS V4-010 đã ghi)
- Việc chủ dự án phải làm tay: xem `docs/v4/HUONG-DAN-DEPLOY-V4.md` (từng bước, có lệnh và kết quả mong đợi).

## TASK-V4-28 — Kiểm tra tổng đợt 4 — ✅ phần agent (báo cáo `docs/v4/V4-28-REPORT.md`; các dòng ⏸️ chờ deploy / chủ dự án)
- Ngày: 2026-10-15
- Commit: `docs(v4): V4-28 báo cáo kiểm tra tổng đợt 4`. Commit V4-27: `d7aaa15`
- File đã sửa / tạo: TẠO `docs/v4/V4-28-REPORT.md` (22 dòng, lệnh + kết quả thật), `docs/v4/FINDINGS.md` (V4-012), `docs/v4/PROGRESS.md`. Không sửa code.
- Kiểm chứng: `verify.ps1` | PASS (699 backend, 561 jest, 0 tsc) · 13 nhóm `dotnet test --filter …` theo từng dòng | đều PASS · Playwright chromium | 51 pass / 9 fail ⇒ chạy lại tuần tự 2 pass / 7 fail — 7 test này có từ trước V4 (2 test chạy lại trên `34e50b3` cũng fail; 5 cần backend) · `curl` đọc production (chưa có code V4) để ghi trạng thái trước deploy
- Lệch so với task:
  - Production chưa deploy V4 (`origin/main` = `34e50b3`) ⇒ mọi dòng cần production ghi trạng thái **trước** deploy + lệnh để chủ dự án chạy lại, trạng thái ⏸️.
  - Không chạy Lighthouse (không cài trong dự án, không thêm package; cần bản đã deploy), không chạy `gh` (không cài), không đếm `travelers` (backend local không chạy, DB dev chậm migration — test `AnonymousTraveler` kiểm cùng điều).
  - Để phân biệt lỗi mới / lỗi cũ của Playwright: dựng bản sao tạm frontend `34e50b3` trong scratchpad (`git archive`, nối `node_modules`, `next dev --webpack`), chạy 2 spec, rồi xoá.
- FINDINGS mới: V4-012 (7 test Playwright fail từ trước V4)
- Việc chủ dự án phải làm tay: sau push + migration + deploy, chạy khối lệnh trong `V4-28-REPORT.md` mục "Việc chủ dự án làm…", thử OAuth / lỗi đăng nhập / trang Sức khoẻ, PageSpeed Mobile 5 trang, gửi số liệu chi phí (dòng 22).

## TASK-V4-27 — Riêng tư: xoá vĩnh viễn tài khoản xoá cả chat / check-in / tem; tự xoá chat + GPS quá 12 tháng — ✅ (chờ chủ dự án duyệt bảng Bước 0 + deploy)
- Ngày: 2026-10-15
- Commit: `fix(privacy): V4-27 …` (hash ở mục task kế tiếp). Commit V4-26: `b8fe940`
- **Bước 0 — báo cáo** (không dừng chờ duyệt — chế độ chạy liền; bảng chưa có trong mục 1–2 dùng mặc định ghi ở cột "Xử lý"). Kiểm kê từ `ApplicationDbContextModelSnapshot.cs` + `ApplicationDbContext.cs` (cùng danh sách bảng với Bước 0 V4-06 — DB dev đang chậm migration nên không chạy `pg_constraint` trên đó):

  | Bảng (cột) | Tham chiếu | Xử lý |
  |---|---|---|
  | `chat_messages` (qua `session_id`), `chat_sessions` (`traveler_id`) | traveler | **Xoá** (mục 1) |
  | `checkin_records` (`traveler_id`) | traveler | **Xoá** (mục 1) |
  | `user_stamps`, `user_badges`, `xp_transactions`, `user_gamification_profiles` (`user_id`) | traveler | **Xoá** (mục 1) |
  | `stamps` (`traveler_id`) — bảng tem cũ | traveler | **Xoá** — mặc định: "xoá tài khoản xoá cả tem" (Q9) |
  | `chat_ip_accounts` (`traveler_id`, `ip_hash`) | traveler | **Xoá** — mặc định: băm IP là dữ liệu cá nhân, chỉ dùng chống lạm dụng |
  | `customer_requests` (`traveler_id`, `email`, `account_email`) | traveler + email tài khoản | **Ẩn** (mục 1): `name='(đã xoá)'`, `email` = email ẩn danh của tài khoản, `phone`/`account_email` = null |
  | `passport_accounts` | — | **Ẩn** như cũ (`acc.Anonymize`) |
  | `payment_orders` (`account_id`, `traveler_id`), `payment_events`, `premium_subscriptions` (`traveler_id`) | tài khoản + traveler | **Giữ** (mục 2) |
  | `doll_tokens` (`user_id`), `doll_token_events` (`actor_traveler_id`) | traveler | **Giữ** — câu hỏi mục 7: mặc định (a) |
  | `staff_audit_logs` | — | **Giữ** (mục 2) |
  | `travelers` (`linked_account_id`) | tài khoản | **Giữ** dòng — `payment_orders` FK Restrict; chỉ còn id + cài đặt (`preferences`) |
  | `traveler_vouchers` (`traveler_id`) | traveler | **Giữ** — mặc định: `VoucherRepository` đếm lượt nhận theo voucher (hạn mức / đối soát đối tác); không có dữ liệu liên hệ |
  | `chat_daily_usage`, `chat_quota_usage` (`traveler_id`) | traveler | **Giữ** — mặc định: chỉ bộ đếm câu hỏi / token, không nội dung |
  | `refresh_tokens` (`traveler_id`) | traveler | **Giữ** — đã thu hồi (`AccountSessionRevoker`), tự xoá 7 ngày sau hạn |
  | `analytics_events`, `app_error_logs.actor` | traveler | **Giữ** — tự xoá 90 / 30 ngày (như V4-06 đã duyệt) |

- File đã sửa / tạo: TẠO `backend/Infrastructure/Services/AccountDataEraser.cs` (+ `AccountErasureCounts`), `WebApi/Program.cs` (DI `AddScoped`), `WebApi/Controllers/Admin/UsersController.cs` (`Anonymize` gọi `EraseAsync`; audit summary ghi số dòng từng loại, không email), `Infrastructure/Services/MaintenanceCleanupService.cs` (3 câu dọn 12 tháng, đếm vào log), `frontend/src/app/privacy/page.tsx` (mục "How long we keep data" / "Thời gian lưu giữ"), TẠO `backend/WebApi.IntegrationTests/AccountErasureTests.cs` (2 test: xoá vĩnh viễn — 2 traveler, chat 3 tin, 2 check-in + tem + huy hiệu + XP + tem cũ + IP, 2 phiếu, đơn paid + gói; tài khoản khác không bị đụng; chạy lại lần 2 OK · dọn 12 tháng)
- Kiểm chứng: `dotnet test --filter "AccountErasure|UserAdmin|AdminUserStaffExtras|AnonymousTraveler"` | 19/19 PASS · `verify.ps1` | PASS (699 backend, 561 jest, 0 tsc)
- Lệch so với task:
  - Bước 0 không dừng chờ duyệt (bảng trên); thêm vào danh sách **Xoá** 2 bảng ngoài mục 1: `stamps` (tem cũ), `chat_ip_accounts`; các bảng ngoài mục 1–2 khác: **Giữ** (lý do trong bảng).
  - `EraseAsync(PassportAccount acc, DateTime nowUtc, ct)` thay `EraseAsync(Guid accountId, ct)`: gọi luôn `acc.Anonymize` + lưu **trong cùng transaction** với các câu xoá (không có trạng thái "đã xoá dữ liệu nhưng tài khoản chưa ẩn danh"); email cũ đọc trước `Anonymize`, email ẩn danh lấy từ `acc.Email` sau `Anonymize` (không chép định dạng). Transaction chạy trong execution strategy (Npgsql bật retry — như `PaymentService`).
  - `chat_sessions` **không có** `created_at` ⇒ câu dọn phiên dùng `started_at`.
  - Câu dọn GPS thêm `OR accuracy IS NOT NULL` vào điều kiện (bản ghi toạ độ 0 nhưng còn độ chính xác cũng được dọn).
  - `/privacy`: `updated` đã là 15/10/2026 (V4-21) ⇒ không đổi. Câu chứng từ thanh toán ghi "order code, amount, time" như task; mục "Payments" sẵn có đã ghi thêm thông báo thanh toán được lưu.
  - Test viết sau code (cùng commit). Không thêm test FE cho `/privacy` (task không yêu cầu).
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: duyệt bảng Bước 0 (đặc biệt 2 bảng thêm **Xoá** và `traveler_vouchers` **Giữ**); trả lời câu hỏi búp bê (mặc định (a) giữ nguyên); deploy BE + FE (không có migration); dọn 12 tháng tự chạy ở lần đo sức khoẻ kế tiếp — xem log `Maintenance cleanup: … chat messages … check-in GPS cleared`.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-26 — Lưu token xác minh email / đặt lại mật khẩu dạng SHA-256 — ✅ (chờ migration + deploy BE)
- Ngày: 2026-10-15
- Commit: `fix(security): V4-26 …` (hash ở mục task kế tiếp). Commit V4-25: `96f615b`
- File đã sửa / tạo: TẠO `Domain/Common/TokenHash.cs` (`NewRaw`, `Sha256Hex`, `Matches` — `FixedTimeEquals`), `Domain/Entities/PassportAccount.cs` (2 hàm sinh token trả token gốc, lưu băm; `VerifyEmail` / `ResetPassword` so băm; `CreateByAdmin(…, out rawResetToken)` giữ hạn 72 giờ; `ChangeEmailByAdmin` trả token gốc), `Infrastructure/Repositories/PassportAccountRepository.cs` (băm trước khi tra), `WebApi/Controllers/AuthController.cs`, `WebApi/Controllers/Admin/UsersController.cs` (gửi thư bằng giá trị trả về), migration `20261015145555_HashAccountTokens` (2 câu `UPDATE` của task; `Down` không làm gì — không đảo được băm), TẠO `WebApi.IntegrationTests/TokenHashTests.cs` (5 test + SMTP giả `TokenCapturingEmail` bắt token trong link), sửa `AuthFlowTests.cs`, `PasswordUpgradeTests.cs`, `AdminVerifyEmailTests.cs`, `Domain.Tests/Entities/PassportAccountAdminTests.cs`
- Kiểm chứng: `dotnet test --filter "TokenHash|AuthFlow|UserAdmin|AdminVerifyEmail|PasswordUpgrade|PassportAccount"` | PASS (8 domain + 38 integration) · `grep -rn "\.EmailVerificationToken\|\.PasswordResetToken" backend/WebApi --include=*.cs` | chỉ còn `PasswordResetTokenExpiresAt` (kiểm hạn) — không còn chỗ đọc token để gửi thư · `verify.ps1` | PASS (697 backend, 561 jest, 0 tsc)
- Lệch so với task:
  - `CreateWithEmailPassword` không còn tự sinh token (trước đây gán token ngay khi tạo) — `Register` gọi `GenerateEmailVerificationToken()` lấy token gốc trước khi lưu; đây là nơi gọi duy nhất ngoài test.
  - Cột 2 token là `text` (không `HasMaxLength`) ⇒ không nới độ dài, không sửa `ApplicationDbContext`.
  - Test cũ đọc thuộc tính token: lấy token gốc từ thư (SMTP giả) hoặc sinh lại token qua DB trong test; test migration chạy **đúng câu SQL** của migration qua lớp con `HashAccountTokensUp` (không chép SQL vào test), chạy 2 lần để kiểm không băm 2 lần.
  - Thêm `TokenHash.NewRaw()` (1 chỗ sinh token gốc cho 2 hàm) thay vì gọi `RandomNumberGenerator` 2 nơi.
  - Test viết sau code (cùng commit).
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: tạo nhánh Neon sao lưu ⇒ chạy migration `HashAccountTokens` ⇒ deploy BE **ngay sau** (giữa 2 bước link mới do bản cũ phát ra sẽ hỏng — làm liền tay, giờ ít người). Thử: đăng ký tài khoản thử ⇒ bấm link xác minh; quên mật khẩu ⇒ đặt lại.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-25 — Thêm `Permissions-Policy`, bỏ `X-XSS-Protection` — ✅ (chờ deploy + thử tay trên điện thoại)
- Ngày: 2026-10-15
- Commit: `fix(security): V4-25 …` (hash ở mục task kế tiếp). Commit V4-24: `a93ac71` · `ee75628` · `5baf873` · `d0f0605` · `7164951`
- File đã sửa: `frontend/public/_headers` (khối `/*`: bỏ `X-XSS-Protection`, thêm `Permissions-Policy: camera=(self), microphone=(self), geolocation=(self), payment=(), usb=(), serial=(), bluetooth=(), browsing-topics=()`), `backend/WebApi/Program.cs` (bỏ `X-XSS-Protection`, thêm `Permissions-Policy: camera=(), microphone=(), geolocation=()`), `WebApi.IntegrationTests/HealthEndpointTests.cs` (+ kiểm `Permissions-Policy`, không còn `X-XSS-Protection`)
- Kiểm chứng: `dotnet test --filter "Hardening|CookieFlags|HealthEndpoint"` | 13/13 PASS · `verify.ps1` | PASS (692 backend, 561 jest, 0 tsc) · `curl -sI https://vitale.com.vn/vi` và thử quyền trên điện thoại — sau deploy (việc tay)
- Lệch so với task:
  - Không có test nào kiểm `X-XSS-Protection` (grep rỗng) ⇒ thêm kiểm header mới vào test header sẵn có `HealthEndpointTests.SecurityHeaders_ArePresent` (bộ lọc mục 5 không chứa test đó — chạy thêm `HealthEndpoint`).
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy FE + BE; `curl -sI https://vitale.com.vn/vi | grep -i "permissions-policy\|x-xss"` ⇒ có `permissions-policy`, không `x-xss-protection`; trên điện thoại: quét QR, bấm ghi âm câu hỏi, check-in GPS ⇒ trình duyệt vẫn hỏi quyền và chạy.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-24 — Dọn dẹp: JWT khỏi body, email khỏi log, SSL bắt buộc, gỡ thư viện thừa, xoá file rác — ✅ (5 commit; chờ chủ dự án duyệt bảng Bước 0)
- Ngày: 2026-10-15
- Commit: L1 `a93ac71` · L7 `ee75628` · L9 `5baf873` · L10 `d0f0605` · L11 `chore: V4-24 …` (hash ở mục task kế tiếp). Commit V4-23: `b9680cb`
- **Bước 0 — báo cáo** (không dừng chờ duyệt — chế độ chạy liền; chỉ xoá thứ không có nơi đọc):

  | File / gói | Trong git? | Nơi tham chiếu (ngoài chính nó, ngoài `docs/`) | Xử lý |
  |---|---|---|---|
  | `chat_stream_q1…q10_report.txt`, `chat_test_results.txt`, `test-jwt.cs` | đã xoá từ `df54b97` | `scripts/test_chat_v4.ps1` **ghi** `chat_test_results.txt` (không đọc) | chỉ thêm `.gitignore` |
  | `list_pretty.txt` | có | `scripts/db_format_output.ps1` **ghi** ra | `git rm` |
  | `swagger.json` | có | chỉ đường dẫn runtime `/swagger/v1/swagger.json` (Program.cs), không phải file này | `git rm` |
  | `swagger2.json`, `test_api.json` | có | không | `git rm` |
  | `v327_data.html` | có | `scripts/db_format_full_table.ps1` **ghi** ra | `git rm` |
  | `.superpowers/sdd/workspace/kb-debug-last.txt` | có | không | `git rm` (các file khác trong `workspace/` vẫn được theo dõi) |
  | `backend/obj/Api.EntityFrameworkCore.targets` | có | không (không còn project `Api`) | `git rm` |
  | `data_export_vi.csv` | có | **đọc** bởi `scripts/db_format_full_table.ps1`, `db_format_output.ps1`, `db_prettify_for_user.ps1`; ghi bởi `db_export.ps1` | **giữ** — chờ chủ dự án trả lời |
  | npm `@supabase/supabase-js`, `@microsoft/signalr`, `html2canvas`, `@types/html2canvas`, `jwt-decode`, `@react-oauth/google` | — | 0 chỗ (`grep` ts/tsx/js/mjs/cjs/json, trừ `package*.json`, `node_modules`, `.next`, `out`) | `npm uninstall` |
  | Log có email (11 dòng) | — | `AuthController.cs` 301, 306, 419, 435, 442, 459, 462, 505; `SmtpEmailService.cs` 201, 227, 233 | thay bằng `{AccountId}` / `{Subject}` / bỏ tham số |

- File đã sửa / tạo / xoá: **L1** `RefreshTokenResponse.cs` (bỏ `Token`), XOÁ `LoginResponse.cs`, `LinkAccountResponse.cs`, `AuthController.cs` (login + refresh không trả JWT), `Program.cs` (bỏ luật rate limit `/auth/link-account`), XOÁ `frontend/src/app/auth/facebook/callback/page.tsx`, `lib/api.ts` (bỏ `authApi.linkAccount`), `AuthFlowTests.cs` (+ kiểm body), `FINDINGS.md` (V4-003 ✅) · **L7** `AuthController.cs`, `SmtpEmailService.cs` · **L9** `Program.cs` (`NormalizePostgresConnectionString` thành `public static` của `Program`, mặc định `Require`), TẠO `ConnectionStringTests.cs` (9 ca) · **L10** `package.json`, `package-lock.json` · **L11** 7 file `git rm`, `.gitignore`; `docs/LESSONS.md` (L-019)
- Kiểm chứng: `dotnet test --filter "ConnectionStringTests|AuthFlowTests"` | 16/16 PASS · `grep -rn "{Email}" backend --include=*.cs \| grep -i Log` | rỗng · `npm run build` | PASS · `verify.ps1` | PASS (692 backend, 561 jest, 0 tsc) · lần verify đầu: `tsc 2 error` giả do `.next/**/types/validator.ts` cũ còn trỏ trang vừa xoá ⇒ xoá `.next/dev/types`, build lại (L-019)
- Lệch so với task:
  - **Bước 0 không dừng chờ duyệt**: làm báo cáo (bảng trên), chỉ xoá file / gói không có nơi đọc; giữ `data_export_vi.csv`.
  - L1: không test nào đọc JWT từ body (đều tự sinh bằng `IAuthenticationService.GenerateJwt`) ⇒ **không** tạo `Utils/AuthCookie.cs`; thêm kiểm "body không có `jwt`/`token`" vào `AuthFlowTests` (login + refresh). `LoginResponse`, `LinkAccountResponse` không còn nơi dùng (login trả object ẩn danh) ⇒ xoá 2 file thay vì bỏ trường. `/auth/link-account` không tồn tại ⇒ xoá trang `auth/facebook/callback`, `authApi.linkAccount`, luật rate limit (theo đề xuất FINDINGS V4-003).
  - L7: `SmtpEmailService` log `Subject` thay địa chỉ nhận; giữ `LogDebug("Email body")` của chế độ giả lập (chỉ khi không cấu hình SMTP — máy dev).
  - L9: thêm test (trước đây hàm cục bộ trong `Program.cs`, không test được); IPv6 khác `::1` ⇒ `Require`.
  - L11: mẫu `.gitignore` neo ở gốc (`/swagger*.json` …) để không chặn nhầm file cùng tên trong thư mục con; `bin/`, `obj/` đã có (`[Bb]in/`, `[Oo]bj/`); thêm `.playwright-mcp/` (ảnh / log của công cụ trình duyệt).
  - 1 lần `verify.ps1` + `npm run build` cho trạng thái cuối của cả 5 phần (các phần độc lập), rồi tách 5 commit theo phần (2 file có thay đổi của 2 phần — `AuthController.cs`, `Program.cs` — stage theo hunk).
- Bài học mới: L-019 (xoá trang Next ⇒ `.next/**/types/validator.ts` cũ làm `tsc`/build lỗi giả).
- FINDINGS mới: không (V4-003 ✅)
- Việc chủ dự án phải làm tay: duyệt bảng Bước 0; trả lời có xoá `data_export_vi.csv` không; deploy BE + FE; sau deploy: đăng nhập web, F5, chờ 20 phút thao tác (làm mới phiên), đăng xuất — đều chạy. Máy build FE khác máy này: không cần gì (`.next` sạch).
- Effort đề xuất cho task kế tiếp: L

## TASK-V4-23 — Hiệu năng: traveler 1 lần/request (async), email tài khoản chữ thường dùng chỉ mục — ✅ (chờ chủ dự án kiểm dữ liệu trước migration)
- Ngày: 2026-10-15
- Commit: `perf(api): V4-23 …` (hash ở mục task kế tiếp). Commit V4-22: `00efcf9` (nhánh `v4-22-sitemap`) + docs `0d2683f`
- File đã sửa / tạo: TẠO `WebApi/Middleware/CurrentTravelerMiddleware.cs`; `Program.cs` (1 dòng `UseMiddleware` ngay sau `UseRateLimiter()`); `BaseController.cs` (claim `tid` ⇒ dùng traveler middleware đã đọc, không có ⇒ 401, không truy vấn lại; ghi chú `ponytail:` ở nhánh tạo khách ẩn danh); `PassportAccount.cs` (`CreateWithOAuth`, `CreateWithEmailPassword` ⇒ `Trim().ToLowerInvariant()`); `PassportAccountRepository.cs` (`GetByEmailAsync` so `a.Email == e`); TẠO migration `20261015142208_NormalizeAccountEmails` (chỉ SQL dữ liệu, snapshot không đổi); `Admin/AdminPaymentsController.cs` (gán theo email: bỏ `ToLower()` — chỗ so email còn sót, mục 4 bước 4); TẠO `WebApi.IntegrationTests/CurrentTravelerTests.cs` (6 test)
- Kiểm chứng: `dotnet test --filter "CurrentTraveler|AnonymousTraveler|AuthFlow|OAuthSignIn"` | 28/28 PASS · test đếm truy vấn chạy trên code cũ (cất tạm `BaseController.cs` + `Program.cs`) ⇒ FAIL "found 2" ở `GET gamification/status` ⇒ test bắt đúng lỗi · `grep -rn "GetAwaiter().GetResult()" backend/WebApi` ⇒ chỉ còn nhánh tạo traveler ẩn danh (V4-06) · `verify.ps1` | PASS (683 backend, 561 jest, 0 tsc)
- Lệch so với task:
  - Middleware lưu traveler của JWT ở khoá riêng `Items["JwtTraveler"]`, **không** ghi đè `Items["CurrentTraveler"]`: luồng đăng nhập (`AuthController` ~dòng 357–375) dùng khoá đó như "phiên ẩn danh hiện tại"; nếu ghi traveler của JWT cũ vào đó, đăng nhập tài khoản B khi đang cầm JWT của A (nhánh B chưa có traveler) sẽ trả JWT cho traveler của A. Khi có JWT, middleware ẩn danh vốn không đặt khoá đó ⇒ "ghi đè cookie ẩn danh" không xảy ra trên thực tế.
  - Không đặt cờ `Items["CurrentTravelerMissing"]` (không ai đọc): `BaseController` thấy claim `tid` mà không có traveler ⇒ 401 luôn; middleware ghi 1 dòng Warning như log cũ.
  - Có JWT của traveler đã xoá: `TryGetTraveler()` nay trả 401 thay vì `null` (trước đây chat sẽ chạy như khách) — đúng mục 4 bước 2(a).
  - Test 1 đo cả `GET gamification/status` (action dùng `CurrentTraveler` 2 lần) ngoài `GET auth/profile` — profile trên code cũ vốn đã 1 truy vấn nên một mình nó không phân biệt được.
  - Đếm truy vấn bằng `DbCommandInterceptor` gắn qua `ConfigureDbContext` (EF Core 9) trong host test riêng.
  - Test viết sau code.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: **trước khi chạy migration** trên Neon: `select lower(trim(email)) e, count(*) from passport_accounts group by 1 having count(*) > 1;` ⇒ phải 0 dòng (có dòng ⇒ dừng, gửi agent số dòng, không gửi email); nhánh sao lưu Neon ⇒ migration `NormalizeAccountEmails` ⇒ deploy BE.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-22 — Thanh toán P9: bật thật (live) — 🟡 phần agent xong ở nhánh `v4-22-sitemap`; chờ chủ dự án làm các bước tay
- Ngày: 2026-10-15
- Commit: `00efcf9` trên nhánh `v4-22-sitemap` (chưa gộp vào `main`). Commit V4-21: `12ec962`
- File đã sửa / tạo (trên nhánh): `frontend/src/lib/seo.ts` (`PUBLIC_SCREENS` + `'premium'` ⇒ vào sitemap và không còn `noindex`), `lib/__tests__/seo.test.ts` (+1 test), TẠO `app/__tests__/sitemap.test.ts` (1 test)
- Kiểm chứng: `npx jest seo sitemap` | 5/5 PASS · `verify.ps1` (chạy trên nhánh) | PASS (677 backend, 563 jest, 0 tsc) · mục tiêu 1, 2 và `curl …/sitemap.xml` là việc tay — chưa làm
- Lệch so với task:
  - Commit ở **nhánh riêng** `v4-22-sitemap`, không ở `main`: deploy FE làm tay từ `main`, và chủ dự án sẽ deploy các task V4 trước khi bật bán ⇒ nếu ở `main`, sitemap + bỏ `noindex` sẽ lên production sớm (trái ý "chỉ push khi xong bước tay 4"). Nhánh chỉ đổi 3 file FE ⇒ gộp sau không xung đột.
  - Thêm test sitemap (trước đây chưa có test cho `app/sitemap.ts`).
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: toàn bộ mục 4 "Chủ dự án" của task — (1) nhánh sao lưu Neon → (2) migration `AddPayments` (cùng `AddTtsChars`, `AddEmailSendLog` nếu chưa chạy) → (3) biến live trên Cloud Run, vẫn `PAYMENTS_ENABLED=false`, deploy BE rồi FE → (4) `PAYMENTS_TEST_EMAILS=<email của bạn>` + `PAYMENTS_ENABLED=true`, mua thật 4,99 USD (PayPal) và 100.000 đ (QR), Manager hoàn lại + "Đánh dấu đã hoàn tiền" → (5) để trống `PAYMENTS_TEST_EMAILS` → (6) 7 ngày đầu xem tab "Giao dịch chưa khớp" + PayPal Activity. Điều kiện trước: đã thử sandbox PayPal + SePay Test mode (FINDINGS V4-009), đã duyệt văn bản V4-21. Xong bước 4 ⇒ báo agent gộp `v4-22-sitemap` vào `main`, verify, push; deploy FE ⇒ `curl -s https://vitale.com.vn/sitemap.xml | grep premium` có `/en/premium`, `/vi/premium`.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-21 — Thanh toán P8: điều khoản Premium & hoàn tiền, chính sách riêng tư phần thanh toán — ✅ (chờ chủ dự án duyệt văn bản)
- Ngày: 2026-10-15
- Commit: `docs(legal): V4-21 …` (hash ở mục task kế tiếp). Commit V4-20: `e39db12`
- File đã sửa / tạo: `app/terms/page.tsx` (mục 5 `id: 'premium'` "Premium & payments" / "Premium & thanh toán" trước mục "Changes"; câu đồng ý lấy thẳng từ `locales` ⇒ luôn trùng chữ ô đồng ý; `updated` 15/10/2026), `app/privacy/page.tsx` (mục 3 "Payments" / "Thanh toán"; `updated` 15/10/2026), `components/site/LegalPage.tsx` (`id?` cho mục, gắn vào tiêu đề + `scroll-mt-24`), `components/premium/PremiumScreen.tsx` (link `/terms#premium` dưới ô đồng ý, cùng tab), `lib/locales/{en,vi}.ts` (`premium.terms`), `PaymentReceipt.{en,vi}.html` (dòng cuối chính sách: link `{{FrontendUrl}}/terms#premium`); test: TẠO `app/terms/__tests__/page.test.tsx` (3), `PremiumScreen.test.tsx` (+ kiểm link), `PaymentEmailTests.cs` (+ kiểm link)
- Kiểm chứng: `npx jest src/app/terms src/components/premium` | 20/20 PASS · `npx tsc --noEmit` | 0 lỗi · eslint các file sửa: 0 lỗi · `verify.ps1` | PASS (677 backend, 561 jest, 0 tsc) · Tay (Playwright 390×844 trên `next dev`): `/terms#premium` EN và VI cuộn tới mục 5, tiêu đề nằm ngay dưới header dính (top 152 px, header 65 px), không tràn ngang
- Lệch so với task:
  - `/privacy`: 11.4 ghi "ViTale chỉ lưu mã đơn, số tiền, mã giao dịch, thời điểm", nhưng code V4-14…16 lưu **nguyên thông báo webhook** (`payment_events.payload`) — có thể chứa tên, email PayPal của người trả (sự kiện `CHECKOUT.ORDER.APPROVED`, khiếu nại) và nội dung chuyển khoản. Viết theo đúng thực tế: "lưu mã đơn, số tiền, mã giao dịch, thời điểm **và thông báo thanh toán gửi về** (có thể gồm tên, email PayPal hoặc nội dung chuyển khoản)"; giữ ý "không nhận, không lưu số thẻ"; nêu SePay là dịch vụ báo giao dịch chuyển khoản. Muốn đúng nguyên văn 11.4 thì phải bỏ bớt dữ liệu trong `payload` (việc riêng, chưa làm).
  - Tên loại phiếu tiếng Anh: "Account help" (đúng chữ trên form Liên hệ) thay vì "Account support" như task; sửa luôn thư biên nhận EN và câu trợ giúp màn QR (`premium.qr.help`) cho khớp. Thư xác nhận phiếu vẫn gọi "Account support" ⇒ FINDINGS V4-011.
  - Mục điều khoản có thêm 2 ý đã là quyết định sẵn (không phải cam kết mới): cần đăng nhập + email đã xác minh (D4), biên nhận gửi qua email (D10).
  - Thêm `scroll-mt-24` cho tiêu đề mục pháp lý (chỉ đổi chỗ dừng khi cuộn tới neo, không đổi giao diện).
  - Test viết sau code.
- FINDINGS mới: V4-011 (nhãn "Account support" / "Account help").
- Việc chủ dự án phải làm tay: đọc duyệt văn bản EN + VI (`/terms` mục 5, `/privacy` mục 3) trước khi bật thật (V4-22); muốn ghi tên người bán / người nhận tiền thì báo agent tên hiển thị; deploy FE + BE (thư biên nhận).
- Effort đề xuất cho task kế tiếp: L

## TASK-V4-20 — Thanh toán P7: trang Manager "Thanh toán" — ✅ code + test (chờ Manager thử trên sandbox)
- Ngày: 2026-10-15
- Commit: `feat(admin): V4-20 …` (hash ở mục task kế tiếp). Commit V4-19: `4568e9e` (+ docs `4258e22`)
- File đã sửa / tạo: `StaffAuditActions.cs` (+3 hằng `payment.*`); `PaymentService.cs` (`MarkRefundedAsync` — UPDATE có điều kiện `status='paid'`; `RefundQuote` tĩnh; tách `CancelSubscriptionAsync` dùng chung cho nhánh `reversed` cũ và hoàn tiền); TẠO `Controllers/Admin/AdminPaymentsController.cs` (7 endpoint); `ReportDtos.cs` + `ReportsController.cs` (`paymentsMonthUsdCents`, `paymentsMonthVnd`); TẠO `AdminPaymentsTests.cs` (7 test); FE: TẠO `app/admin/payments/page.tsx`, `components/admin/payments/PaymentActionDialog.tsx`, `lib/adminPayments.ts`; `adminNav.ts`, `AdminSidebar.tsx` (icon `Wallet`), `dashboard/ManagerDashboard.tsx` (nhóm "Thanh toán Premium"), `lib/adminReports.ts` (kiểu), `lib/adminApi.ts` (câu tiếng Việt cho 5 mã lỗi mới); test: `adminNav.test.ts` (+1), TẠO `components/admin/payments/__tests__/PaymentActionDialog.test.tsx` (5), `app/admin/payments/__tests__/page.test.tsx` (2)
- Kiểm chứng: `dotnet test --filter "FullyQualifiedName~AdminPayments|FullyQualifiedName~StaffRole"` | 19/19 PASS · `npx jest adminNav payments` | 14/14 PASS · `npx tsc --noEmit` | 0 lỗi · eslint các file sửa: 0 lỗi · `verify.ps1` | PASS (677 backend, 558 jest, 0 tsc)
- Lệch so với task:
  - Kích hoạt tay ghi `provider_payment_id = "manual-{staffId}-{mã đơn}"` thay vì `"manual-" + staffId`: cột có chỉ mục UNIQUE ⇒ cùng 1 Manager kích hoạt tay đơn thứ 2 sẽ lỗi trùng.
  - `events?status=all` = đang mở + đã xử lý (không liệt kê `processed`/`ignored` — giao dịch bình thường, không cần Manager xem).
  - Gán theo email: ghi chú đơn mới = "Tạo tay từ giao dịch {id}. {ghi chú Manager}" (gộp 2 ý vì `MarkPaidAndGrantAsync` ghi ghi chú 1 lần).
  - Đánh dấu hoàn tiền **nối** ghi chú vào `manager_note` cũ (`… | ghi chú mới`, cắt 500 ký tự) thay vì ghi đè — giữ lịch sử ghi chú kích hoạt tay.
  - `grant`/`assign` trả `{ code, status }`; `resolve` trả 204; danh sách trả thêm `page`, `pageSize` (dùng `ToPagedAsync` chung).
  - Sửa thêm ngoài danh sách file: `lib/adminApi.ts` (backend trả câu tiếng Anh ⇒ thêm câu tiếng Việt cho `PAYMENT_ORDER_NOT_FOUND`, `PAYMENT_EVENT_NOT_FOUND`, `PAYMENT_INVALID_STATE`, `PAYMENT_ALREADY_PAID`, `ACCOUNT_NOT_FOUND`), `AdminSidebar.tsx` (bảng icon chưa có `Wallet`), `ManagerDashboard.tsx` + `lib/adminReports.ts` (trang `dashboard/page.tsx` chỉ chọn thành phần theo vai trò — ô doanh thu đặt trong thành phần của Manager, Admin không thấy), `ReportDtos.cs`.
  - Ô "Doanh thu tháng này" đặt trong nhóm riêng "Thanh toán Premium" kèm link sang `/admin/payments`; luôn là tháng hiện tại giờ VN, không theo khoảng ngày đang chọn trên dashboard (ghi rõ trên ô).
  - Hộp thoại hoàn tiền: nút "Xác nhận" khoá đến khi tải xong số hoàn đề xuất (tránh gửi `revokePremium` mặc định trước khi biết còn trong 14 ngày hay không).
  - Test Jest viết sau code; thêm 2 file test ngoài mục 5 (hộp thoại, trang).
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: đăng nhập tài khoản Manager thử 3 hành động (kích hoạt tay, gán giao dịch chưa khớp, đánh dấu đã hoàn tiền) trên dữ liệu sandbox; deploy BE + FE.
- Effort đề xuất cho task kế tiếp: L

## TASK-V4-19 — Thanh toán P6: hiệu ứng mở khoá & chúc mừng mới — ✅ đã thay vào site (chờ chủ dự án duyệt video)
- Ngày: 2026-10-15
- Commit: `4568e9e` (code) + commit docs bổ sung mục này (script ghi PROGRESS lỗi, lệnh commit vẫn chạy — L-018). Commit V4-18: `0ee653e`
- File đã sửa / tạo: `components/dolls/UnlockCelebration.tsx` (viết lại: lớp phủ portal, props `variant/language/imageUrl/name/premiumUntil/onContinue/onClose`), `app/globals.css` (keyframes `celebrate-*`, tắt khi giảm chuyển động), `app/scan/ScanClient.tsx`, `components/premium/PremiumScreen.tsx` (bỏ `PremiumCelebration*` tạm, export `NANG_TAM_IMAGE`), `components/Canvas.tsx`, `lib/locales/{en,vi}.ts` (mục `celebrate`; bỏ 2 chuỗi tạm `premium.celebrateTitle/Caption`); test: TẠO `components/dolls/__tests__/UnlockCelebration.test.tsx` (10 test), sửa `app/scan/__tests__/ScanClient.test.tsx`, `e2e/premium.spec.ts`
- Kiểm chứng: `npx jest UnlockCelebration src/app/scan src/components/premium` | 31/31 PASS · `npx playwright test e2e/premium.spec.ts e2e/scan-claim.spec.ts --project=chromium --workers=1` | 6/6 PASS · `verify.ps1` | PASS (670 backend, 550 jest, 0 tsc) · `git status`: không còn `app/dev-celebration/`
- Bước 1 (bản xem thử): trang tạm `app/dev-celebration` (đã xoá, không commit) + 12 video `.webm` ở `C:/Users/Admin/Desktop/ViTale-review/v4-19/` (điện thoại 390×844 và máy tính 1440×900 × 6 trường hợp: QR mới, QR đã có, Online, Online EN, giảm chuyển động, chạm bỏ qua).
- Lệch so với task:
  - **Không dừng chờ duyệt** ở bước 1 (chế độ chạy liền 15/10): quay video rồi làm luôn bước 2. Chủ dự án xem video sau; góp ý ⇒ sửa lại thành phần (1 file + CSS).
  - Thêm prop tuỳ chọn `onClose` (nút "Đóng"; Esc ở khung cuối): hộp chúc mừng đơn chưa chiếu hiện trên mọi trang, không nên ép khách vào chat. Màn Premium cũng có "Đóng" ⇒ còn lại dòng "Premium đến …" + nút trò chuyện.
  - Hiệu ứng là lớp phủ toàn màn hình qua portal (màn có `screen-enter` làm `fixed` neo sai).
  - `ScanClient` vẫn tự vào Trợ lý nhưng sau 5 giây thay vì 1,6 giây (hiệu ứng 3 giây) — không đổi hành vi; test đổi mốc thời gian + chữ.
  - Nút cuối "Trò chuyện với {tên búp bê}" (QR dùng tên búp bê vừa mở); thêm dòng nhỏ "Chạm để bỏ qua".
  - `t.scan.unlocked`, `t.scan.meetNow` không còn dùng — để nguyên trong locales.
- Bài học mới: L-017 (dừng `next dev` nền trên Windows), L-018 (lệnh commit chạy dù script ghi PROGRESS lỗi).
- Việc chủ dự án phải làm tay: xem 12 video ở `Desktop/ViTale-review/v4-19/`, trả lời "duyệt" hoặc góp ý; thử trên iPhone Safari khi quét mã KIỂM THỬ (mượt, chạm bỏ qua được); deploy FE.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-18 — Thanh toán P5: màn Premium (PayPal / QR), quay về từ PayPal, nút nâng cấp, thẻ bản online — ✅ code + test
- Ngày: 2026-10-15
- Commit: `feat(payments): V4-18 …` (hash ở mục task kế tiếp). Commit V4-17: `6f7fe07`
- File đã sửa / tạo: `types.ts` (`ActiveScreen` + `premium`), `lib/routes.ts` (`SCREEN_PATH.premium`), TẠO `app/[lang]/premium/page.tsx`, `Canvas.tsx` (màn + hộp chúc mừng đơn chưa chiếu), TẠO `components/premium/{PremiumScreen,PremiumPayPalReturn,PremiumQrPanel}.tsx`, `usePaymentCelebration.ts`, TẠO `lib/payments.ts`, `lib/api.ts` (kiểu `OnlinePass`), `Chat/GuestLockOverlay.tsx`, `auth/ProfileScreen.tsx`, `lib/locales/{en,vi}.ts` (mục `premium`, `seo.premium`, 4 mã lỗi thanh toán trong `authErrors`, 3 chuỗi thẻ bản online); test: `components/premium/__tests__/*` (4 file, 17 test), `lib/__tests__/routes.test.ts`, `seo.test.ts`, TẠO `e2e/premium.spec.ts` (3 test)
- Kiểm chứng: `npx jest src/components/premium` | 17/17 PASS · `npx playwright test e2e/premium.spec.ts --project=chromium --workers=1` | 3/3 PASS · `npm run build` | có `out/en/premium.html`, `out/vi/premium.html` (title đúng ngôn ngữ, `noindex`) · `verify.ps1` | PASS (670 backend, 540 jest, 0 tsc) · eslint các file mới: 0 lỗi
- Lệch so với task:
  - Chuyển trang sang PayPal dùng lại `navigateTo` của `PendingClaimRunner` (đã tách sẵn để test mock được — jsdom không cho giả `location.assign`).
  - Hiệu ứng tạm (`PremiumCelebration`) và hộp chúc mừng cho đơn chưa chiếu (`PremiumCelebrationDialog`) đặt chung `PremiumScreen.tsx`, không thêm file.
  - "Gửi lại email xác minh": V4-03 không có hàm dùng chung (code nằm trong `AuthScreen`) ⇒ gọi thẳng `/auth/resend-verification` với email tài khoản, lỗi qua `paymentErrorMessage`.
  - `PAYMENT_PROVIDER_ERROR` là 502 mà `authErrorMessage` đổi mọi lỗi ≥ 500 thành câu chung ⇒ `paymentErrorMessage` xử lý riêng mã này (câu "PayPal đang bận…").
  - Tải lại `?qr=CODE`: không có API trả lại thông tin QR theo mã ⇒ `getOrder(code)`; còn `pending` ⇒ gọi lại `POST vietqr/orders` (API trả đúng đơn cũ); `paid` ⇒ hiệu ứng; còn lại ⇒ màn chọn.
  - `?cancelled=`: báo "Bạn đã huỷ thanh toán." phía trên màn chọn (không phải màn riêng). Trang return chỉ bỏ query khi xong hẳn (paid / lỗi); "PayPal đang xử lý" giữ `?return=` để tải lại sẽ hỏi tiếp.
  - Giá VND hiện qua `formatVnd` ("100.000 ₫" — quy ước thiết kế mục 9) thay vì "100.000 đ".
  - Thẻ bản online: nút "Gặp trong 3D" mở thẳng trợ lý (không gọi `setActive` — búp bê không sở hữu qua QR sẽ bị `DOLL_NOT_OWNED`); thêm dòng "Premium đến <ngày>"; số ngày còn lại tính lúc tải.
  - E2E thêm 2 test (tắt bán ⇒ không nút mua; 360 px không tràn ngang). Chỉ chạy Chromium, 1 worker: chạy song song trên `next dev` nguội có lỗi 500 ngẫu nhiên — có cả trên code gốc (FINDINGS V4-010).
  - Test Jest viết sau code.
- FINDINGS mới: V4-010 (e2e song song trên `next dev`); bổ sung V4-009 ý 6 (dispute).
- Việc chủ dự án phải làm tay: xem bằng mắt `/vi/premium`, `/en/premium` trên điện thoại 360 px + PC (5 nhánh mục 1.2, dùng `PAYMENTS_TEST_EMAILS` khi thử sandbox); deploy FE (khi `PAYMENTS_ENABLED=false` trang chỉ hiện "sẽ sớm có mặt").
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-17 — Thanh toán P4: thư biên nhận + thư Manager, bản online trong "Búp bê của tôi" — ✅
- Ngày: 2026-10-15
- Commit: `feat(payments): V4-17 …` (hash ở mục task kế tiếp). Commit V4-16: `406b995`
- File đã sửa / tạo: TẠO `Templates/Emails/PaymentReceipt.{en,vi}.html`, `PaymentManagerNotify.html`; `IEmailService` + `SmtpEmailService` (`SendPaymentReceiptAsync`, `SendPaymentManagerNotifyAsync`, `VnTime` internal); `PaymentService` (inject `IEmailService`; `MarkPaidAndGrantAsync` gửi thư **sau** execution strategy/commit; `NotifyManagerAsync` cho unmatched/underpaid/duplicate/refund/chargeback/dispute; `GetOnlinePassAsync`); `OwnedDollDtos.cs` (`OnlinePassDto`, `MyDollsResponse.OnlinePass`); `MeController` (`GET me/dolls`); FE `lib/api.ts` (kiểu `onlinePass`); TẠO `PaymentEmailTests.cs` (6 test, gồm test gửi lại sau khi đã cấp)
- Kiểm chứng: `dotnet test --filter Payment` | 31/31 PASS · `verify.ps1` | PASS (backend 669, 523 jest, 0 tsc; test thứ 6 thêm sau verify, chạy riêng PASS) · ý 6: `grep GetOnlinePassAsync` ⇒ chỉ `PaymentService` + `MeController`, `ChatQuotaService` không gọi
- Lệch so với task:
  - Sửa thêm `SepayPaymentTests.cs` (đổi vài hàm trợ giúp sang `internal` để `PaymentEmailTests` dùng lại cách ký webhook) — ngoài danh sách file.
  - Sửa thêm 1 lỗi của V4-16 trong `MatchSepayAsync`: SePay gửi lại đúng giao dịch đã cấp (lần trước lỗi sau khi cấp, trước khi ghi outcome) ⇒ trước đây thành `duplicate_payment` + thư "Chuyển trùng" sai; nay so `provider_payment_id == id giao dịch` ⇒ `processed`.
  - Thư biên nhận ghi số tiền **đã trả** (`paid_amount_minor`, vd. 120.000 đ khi trả thừa) thay vì giá đơn.
  - `MeController` lấy `PaymentService` qua `HttpContext.RequestServices` (không đổi hàm dựng của controller).
  - Thư khiếu nại PayPal: mã giao dịch đọc ở `disputed_transactions[0].seller_transaction_id` (dự phòng `dispute_id`) — [SANDBOX], thêm vào FINDINGS V4-009 khi thử.
  - Test viết sau code.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: không (xem 2 thư khi thử sandbox V4-15/16).
- Effort đề xuất cho task kế tiếp: H

## TASK-V4-16 — Thanh toán P3: chuyển khoản QR (SePay, MB Bank) — ✅ code + test (chờ SePay Test mode)
- Ngày: 2026-10-15
- Commit: `feat(payments): V4-16 …` (hash ở mục task kế tiếp). Commit V4-15: `18ee0d9`
- File đã sửa / tạo: TẠO `Infrastructure/Services/Payments/SepaySignature.cs`; `PaymentService.cs` (`HandleSepayAsync` + `MatchSepayAsync`, regex `VTL[23456789A-HJKMNP-Z]{8}`); `PaymentsController.cs` (`POST vietqr/orders`); `PaymentWebhooksController.cs` (`POST sepay/webhook`); TẠO `SepayPaymentTests.cs` (6 test phủ đủ 12 ý mục 5)
- Kiểm chứng: `dotnet test --filter Sepay` | 7/7 PASS · `verify.ps1` | PASS (664 backend, 523 jest, 0 tsc)
- Lệch so với task:
  - `vietqr/orders` trả 404 khi thiếu `VIETQR_ACCOUNT_NO` **hoặc** `SEPAY_WEBHOOK_SECRET` (thiếu bí mật thì webhook luôn 401 ⇒ đơn không bao giờ được xác nhận).
  - `bank` trong `qrImageUrl` lấy từ `VIETQR_BANK` (mặc định `MBBank`) thay vì viết cứng; kết quả như đặc tả.
  - Event giao dịch tiền ra ghi `event_type = "transfer_out"` (tiền vào `transfer_in`).
  - Đơn đủ tiền nhưng `MarkPaidAndGrantAsync` trả false (đơn vừa được trả bởi giao dịch khác song song, hoặc đơn đã `cancelled`/`failed`) ⇒ outcome `duplicate_payment` để Manager xem tay.
  - Đơn `underpaid` nhận thêm 1 giao dịch thiếu nữa ⇒ không cộng dồn, outcome `underpaid` (Manager xử lý).
  - 12 ý test gom thành 6 test; test viết trước nhưng RED chỉ ở mức chưa biên dịch.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: V4-16 mục 7 (SePay Test mode giả lập giao dịch + 1 giao dịch thật 100.000 đ).
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-15 — Thanh toán P2: PayPal — ✅ code + test (chờ sandbox)
- Ngày: 2026-10-15
- Commit: `feat(payments): V4-15 …` (hash ở mục task kế tiếp)
- File đã sửa / tạo: TẠO `Infrastructure/Services/Payments/IPayPalClient.cs`, `PayPalClient.cs` (token cache + `SemaphoreSlim`, create/capture/get/verify, không SDK, chỉ log status + `Paypal-Debug-Id`), `PayPalModels.cs` (`PayPalOrderView`, `PayPalWebhookHeaders`); `PaymentService.cs` (`PayPalCaptureAsync`, `HandlePayPalEventAsync`, `RecordEventAsync`/`SetEventOutcomeAsync`, `TrySetStatusAsync`, `OnlinePremiumUntilAsync`); TẠO `WebApi/Controllers/PaymentsController.cs` (offer, paypal/orders, capture, cancel, orders/{code}, unseen, seen), `PaymentWebhooksController.cs`; `Program.cs` (HttpClient "PayPal" 20 giây, DI, 3 luật rate limit); `IChatQuotaService.PremiumDailyLimit` (+ `ChatQuotaService`); TẠO `PayPalPaymentTests.cs` (11 test + `FakePayPalClient`)
- Kiểm chứng: `dotnet test --filter PayPal|PaymentCore` | 19/19 PASS · `verify.ps1` | PASS (658 backend, 523 jest, 0 tsc)
- Lệch so với task:
  - `VerifyWebhookAsync` nhận record `PayPalWebhookHeaders` thay vì `IHeaderDictionary` (Infrastructure không tham chiếu ASP.NET Core); controller đọc 5 header.
  - Điều kiện số tiền so với số tiền **của đơn** (`order.AmountMinor` định dạng "0.00") thay vì đọc lại cấu hình — giống nhau khi giá không đổi, đúng hơn khi đổi giá giữa chừng.
  - Endpoint cần đăng nhập trả `401 LOGIN_REQUIRED` (dự án không dùng `[Authorize]`, dùng mã lỗi có sẵn).
  - `PAYMENT.CAPTURE.COMPLETED` thiếu `custom_id` mà khớp được đơn qua id capture / order PayPal ⇒ vẫn cấp nếu đúng tiền + COMPLETED ([SANDBOX], FINDINGS V4-009).
  - Test viết sau code (RED chỉ ở mức chưa biên dịch).
- FINDINGS mới: V4-009 (các chỗ [SANDBOX] PayPal chưa kiểm thật)
- Việc chủ dự án phải làm tay: V4-15 mục 7 (sandbox: mua, huỷ, đóng tab sau khi duyệt, hoàn tiền) — sau khi FE V4-18 xong.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-14 — Thanh toán P1: bảng, cấu hình, điều kiện mua, cấp Premium — ✅
- Ngày: 2026-10-15
- Commit: `feat(payments): V4-14 …` (hash ở mục task kế tiếp)
- File đã sửa / tạo: TẠO `Domain/Entities/PaymentOrder.cs` (hằng `Statuses`, `Providers`), `PaymentEvent.cs` (`Outcomes`, `outcome` null được); `PremiumSubscription.CreatePaid`; DbContext (2 bảng, unique `code` / `provider_order_id` / `provider_payment_id` / `(provider, provider_event_id)`, index desc, FK Restrict, `payload jsonb`) + migration `AddPayments` (chỉ 2 bảng); TẠO `Infrastructure/Services/Payments/PaymentCode.cs`, `PaymentOptions.cs`, `PaymentService.cs` (`CheckEligibilityAsync`, `CreateOrderAsync`, `MarkPaidAndGrantAsync`); `Program.cs` (DI); `.env.example`; `MaintenanceCleanupService` (+1 dòng `NOT EXISTS payment_orders`); TẠO `PaymentCoreTests.cs` (8 test)
- Kiểm chứng: `dotnet test --filter PaymentCore` | 8/8 PASS · `verify.ps1` | PASS (647 backend, 523 jest, 0 tsc)
- Lệch so với task:
  - `PAYMENTS_ENABLED=true` chỉ bắt buộc 3 bí mật PayPal (`PAYPAL_CLIENT_ID/SECRET/WEBHOOK_ID`); thiếu bí mật SePay không tắt cả hệ thống — webhook SePay (V4-16) tự từ chối khi thiếu `SEPAY_WEBHOOK_SECRET`. Lý do: PayPal làm trước (D8), SePay có thể duyệt chậm hơn.
  - `MarkPaidAndGrantAsync` chạy trong `CreateExecutionStrategy()` (Npgsql bật retry ⇒ transaction tự mở bị chặn) — cùng cách `UnitOfWork.ExecuteInTransactionAsync`.
  - Thêm 1 dòng `NOT EXISTS payment_orders` vào SQL dọn traveler ẩn danh (V4-06: luật "bảng mới chứa id traveler PHẢI thêm"; FK Restrict sẽ làm lệnh dọn lỗi).
  - G1 (`PAYMENTS_TEST_EMAILS`) làm theo mặc định (chủ dự án chốt "mục G theo mặc định").
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: không (migration chạy ở V4-22).
- Effort đề xuất cho task kế tiếp: H

## TASK-V4-13 — Thư khách không chứa tên tự nhập, tối đa 3 thư/địa chỉ/24 giờ — ✅
- Ngày: 2026-10-15
- Commit: `fix(security): V4-13 …` (hash ở mục task kế tiếp)
- File đã sửa / tạo: 8 mẫu thư khách (bỏ `{{FullName}}`/`{{Name}}` ⇒ "Hi," / "Xin chào," / "Thank you!" / "Cảm ơn bạn!"; `RequestStaffNotify.html` giữ), `IEmailService` + `SmtpEmailService` (bỏ tham số tên ở 4 hàm), `AuthController` (Register, ResendVerification — chặn **trước** khi tạo token, ForgotPassword/Welcome chỉ bỏ đối số), `Admin/UsersController` (bỏ đối số), `RequestsController` (thư khách qua throttle, bị chặn ⇒ event `confirmation throttled`, thư nhân viên luôn gửi), TẠO `Domain/Entities/EmailSendLog.cs`, `Infrastructure/Services/EmailRecipientThrottle.cs` (SHA-256 email đã Trim+lower; `EMAIL_PER_RECIPIENT_DAILY` mặc định 3), DbContext + migration `AddEmailSendLog` (chỉ 1 bảng `bigserial` + index), `Program.cs` (DI), `MaintenanceCleanupService` (xoá > 2 ngày), `.env.example`, TẠO `EmailThrottleTests.cs` (6 test)
- Kiểm chứng: `dotnet test --filter EmailThrottle|Requests|UserAdmin|AuthFlow|ErrorLogging|AnonymousTraveler` | 61/61 PASS · `verify.ps1` | PASS (639 backend, 523 jest, 0 tsc)
- Lệch so với task:
  - Bản giả `IEmailService` trong test kế thừa `SmtpEmailService` (chỉ override `SendEmailAsync`) ⇒ không phải sửa.
  - Test vượt giới hạn IP bằng startup filter đổi IP mỗi request (thay cho header `X-Forwarded-For`).
  - Test chạy thẳng sau khi viết code (test RED chỉ ở mức không biên dịch được — `EmailRecipientThrottle` chưa có).
- FINDINGS mới: V4-008 (có đếm thư "Quên mật khẩu" không — chờ chủ dự án quyết)
- Việc chủ dự án phải làm tay: Neon tạo nhánh sao lưu ⇒ migration `AddEmailSendLog` ⇒ deploy BE ⇒ (tuỳ chọn) `EMAIL_PER_RECIPIENT_DAILY=3`. Thử gửi 1 phiếu liên hệ ⇒ thư xác nhận không còn tên.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-12 — Model nén meshopt+WebP, nền WebP, cache 30 ngày — ✅
- Ngày: 2026-10-15
- Commit: V4-11 = `d7ffae8`; V4-12 = `perf(web): V4-12 …` (hash ở mục V4-13)
- Bước 0 (không dừng — chủ dự án cho chạy liền 15/10; ảnh để duyệt trước khi deploy):
  - Lệnh: `npx @gltf-transform/cli@4 optimize public/models/nangtam.glb nangtam.v2.glb --compress meshopt --texture-compress webp --texture-size 2048 --simplify false --flatten false --join false --instance false --palette false --weld false`
  - Kích thước: model 4.038.296 B ⇒ **704.612 B** (texture PNG 4096² ⇒ WebP 2048²); nền `new-bg-texture.svg` 2.248.637 B ⇒ `bg-texture-v2.webp` **63.784 B** (render SVG bằng Playwright Chromium 1920×1080, `sharp` WebP q82).
  - So `glTF` JSON trước/sau: 1 mesh `Cube.001` 22 morph target, tên `extras.targetNames` **giống hệt**; animation `Idle`, `Hello`, `No` (511 kênh mỗi clip) **giống hệt**; 183 node **giống hệt** (gồm `Head`, `Neck` mà `AvatarRenderer` dùng). Thêm `EXT_meshopt_compression`, `EXT_texture_webp`, `KHR_mesh_quantization` (drei `useGLTF` bật meshopt mặc định).
  - Ảnh so sánh (dev server, cùng góc): `frontend/.tmp-v4-12/old-nangtam-{mobile,pc}.png` vs `new-nangtam-{mobile,pc}.png` (+ `-2` sau 2,5 giây), trang chủ `*-home.png` — không thấy khác biệt; không lỗi console. Thư mục này nằm trong `.git/info/exclude` (không commit).
  - Production tải model từ đâu: **chưa chắc** — V3-05 hướng dẫn đặt `NEXT_PUBLIC_DEFAULT_MODEL_URL` = URL R2 ⇒ FINDINGS V4-007.
- File đã sửa / tạo: TẠO `public/models/nangtam.v2.glb`, `public/images/bg-texture-v2.webp`; xoá `public/images/bg-texture.png`; `src/lib/defaultModel.ts` (dự phòng `/models/nangtam.v2.glb`), `AppBackground.tsx`, `BrandLoader.tsx` (`bg-texture-v2.webp`), `public/_headers` (cache 30 ngày cho `/models/*`, `/images/*`, `/audio/*`). Giữ `nangtam.glb`, `new-bg-texture.svg` (FINDINGS V4-002).
- Kiểm chứng: `npm test` | 523 PASS · `npx playwright test e2e/ --project=chromium` | 50 PASS, 7 FAIL — **cùng 7 test fail trên code gốc** (đã cất thay đổi, chạy lại: 7 fail y hệt) vì cần backend/dữ liệu thật (đăng nhập, chat, sản phẩm, bản đồ, hộ chiếu) · `grep "bg-texture.png\|new-bg-texture.svg" src` | rỗng · `verify.ps1` | PASS
- Lệch so với task: không dừng chờ duyệt ở Bước 0 (theo chỉ dẫn 15/10) — ảnh để chủ dự án xem trước khi deploy; chỉ chạy e2e trên chromium (WebKit treo có sẵn — V4-005); không chụp được ảnh "đang nói" (cần TTS thật).
- FINDINGS mới: V4-007 (model production có thể ở R2) — ghi cùng commit V4-13
- Việc chủ dự án phải làm tay: xem 4 cặp ảnh trong `frontend/.tmp-v4-12/`; F12 → Network → lọc `glb` trên vitale.com.vn: nếu là URL R2 ⇒ làm theo V4-007; deploy FE; `curl -sI https://vitale.com.vn/models/nangtam.v2.glb` ⇒ `cache-control: public, max-age=2592000`; thử trên điện thoại 4G (thấy búp bê, vẫy tay, nói có khẩu hình).
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-11 — Nén phản hồi API (brotli/gzip), không nén SSE — ✅
- Ngày: 2026-10-15
- Commit: `perf(api): V4-11 …` (hash ở mục task kế tiếp)
- File đã sửa / tạo: `Program.cs` (`AddResponseCompression` brotli + gzip mức Fastest, MIME mặc định; `UseResponseCompression()` ngay trước bước (1) TraceId), TẠO `CompressionTests.cs` (4 test)
- Kiểm chứng: test mới trước khi sửa | 2 FAIL (br, gzip) + 2 PASS (không header, SSE) · `dotnet test --filter Compression|ChatLimits|TtsBudget|ErrorHandling` | 27/27 PASS · `verify.ps1` | PASS (633 backend, 523 jest, 0 tsc)
- Lệch so với task: test SSE tự seed dòng `hanoi_knowledge` nếu chưa có (không phụ thuộc thứ tự test).
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy BE; `curl -s -o /dev/null -w "%{size_download}\n" -H "Accept-Encoding: br" https://api.vitale.com.vn/api/v1/collections` so với không header ⇒ nhỏ hơn rõ; chat 1 câu ⇒ chữ vẫn hiện dần.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-10 — Job nền theo lịch đo 12 giờ, bỏ dọn mỗi lần khởi động — ✅
- Ngày: 2026-10-15
- Commit: V4-09 commit 1 = `f91f816`; V4-10 = `fix(health): V4-10 …` (hash ở mục task kế tiếp)
- File đã sửa / tạo: `DatabaseProbes.JobsProbe` (snapshot 12 giờ, nhãn "Đo sức khoẻ (12 giờ)", ≥ 120 phút hiện theo giờ), `MaintenanceCleanupService` (bỏ `BackgroundService`/`ExecuteAsync`), `Program.cs` (bỏ `AddHostedService`), `ErrorLoggingTests` (tạo service trực tiếp), TẠO `JobsProbeTests.cs` (4 test)
- Kiểm chứng: test mới trước khi sửa | 2 FAIL (nhãn giờ, còn hosted service) + 2 PASS (Warn/Crit giữ nguyên) · `dotnet test --filter Health|ErrorLogging|JobsProbe|AnonymousTraveler` | 42/42 PASS · `verify.ps1` | PASS (629 backend, 523 jest, 0 tsc)
- Lệch so với task: test `JobsProbe` đặt ở `WebApi.IntegrationTests` (cần DB; probe khác cũng ở đây), mỗi test xoá `job_runs` của 2 job trước khi chèn. Thêm test "không còn là hosted service".
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy BE; Actions → health-snapshot → Run workflow; trang Sức khoẻ ⇒ "Job nền" xanh.
- Effort đề xuất cho task kế tiếp: L

## TASK-V4-09 — Proxy `/api/v1/*` bằng Worker `vitale` — ⏸ commit 1 xong
- Ngày: 2026-10-15
- Commit: `fix(infra): V4-09 …` (hash ở mục task kế tiếp). Commit 2 (`health-snapshot.yml` ⇒ `https://vitale.com.vn/api/v1/...`) **chưa làm** — chỉ làm sau khi chủ dự án xong bước tay 5 (`REQUIRE_PROXY_SECRET=true`); làm trước sẽ làm workflow đỏ.
- File đã sửa / tạo: `git mv` `functions/api/v1/[[path]].ts` ⇒ `worker/proxy.ts`, `functions/__tests__/proxy.test.ts` ⇒ `worker/__tests__/proxy.test.ts`; TẠO `worker/index.ts`, `worker/__tests__/index.test.ts`, `wrangler.jsonc`; `tsconfig.json` (`exclude` `worker`), `public/_headers` (bỏ khối `*.pages.dev`), `ExternalProbes.CloudflareProbe` (`workersInvocationsAdaptive`, `scriptName: "vitale"`, từ 00:00 UTC), `SystemHealthTests` (+1 test probe, `FakeHttp` ghi body), dòng đầu `docs/v3/V3-04-HUONG-DAN-CLOUDFLARE.md`.
- Kiểm chứng: `npm test -- worker` | 9/9 PASS · test probe mới trước khi sửa | FAIL (KeyNotFound) · `dotnet test --filter Health` | 22/22 PASS · `npm run build` + `npx wrangler@4 deploy --dry-run` (wrangler 4.151.0) | đọc 551 file tĩnh, bundle 2,31 KiB, binding `ASSETS` — đã xoá thư mục dry-run · `verify.ps1` | PASS (625 backend, 523 jest, 0 tsc)
- Lệch so với task: thêm test `/api/v10` ⇒ ASSETS (đảm bảo không khớp tiền tố nhầm). Tên trường GraphQL Workers **[CHƯA KIỂM THẬT]** — kiểm ở bước tay 7.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: mục 7 của task, đúng thứ tự 0 → 8 (bí mật proxy, biến runtime Worker kiểu Secret, đổi Deploy command thành `npx wrangler deploy`, OAuth redirect URI, `NEXT_PUBLIC_API_URL=/api/v1`, `REQUIRE_PROXY_SECRET=true` rồi báo agent làm commit 2, tắt route `workers.dev`).
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-08 — Cookie `SameSite=Lax` + `Secure`, HSTS 1 ngày — ✅
- Ngày: 2026-10-15
- Commit: `fix(security): V4-08 …` (hash ở mục task kế tiếp)
- File đã sửa / tạo: `AuthController.cs` (4 chỗ `SameSite = Lax`; `IsProductionCookieMode` theo `IWebHostEnvironment`; xoá `vitale_session` cùng `Domain`), `AnonymousIdentityMiddleware.WriteSessionCookie` (`Secure = !IsDevelopment`, `Lax`), `Program.cs` (HSTS `max-age=86400` ngoài Development), `frontend/public/_headers`, TẠO `CookieFlagsTests.cs` (5 test)
- Kiểm chứng: test mới trước khi sửa | 3 FAIL (thiếu Secure / HSTS) · `dotnet test --filter CookieFlags|AuthFlow|Hardening|AnonymousTraveler|OAuthSignIn` | 32/32 PASS · `verify.ps1` | PASS (624 backend, 519 jest, 0 tsc)
- Lệch so với task:
  - `ViTaleApiFactory` chạy môi trường **Development** (plan ghi "không phải Development") ⇒ test hành vi production dùng host `WithWebHostBuilder(UseEnvironment("Production"))`; thêm 1 test Development (Lax, không Secure) và kiểm Development không có HSTS.
  - `IsProductionCookieMode` đổi từ đọc `_config["ASPNETCORE_ENVIRONMENT"]` sang `IWebHostEnvironment.IsDevelopment()` (cùng kết quả trên production; cần để test được, và khớp cách middleware session làm).
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy BE + FE; thử tay đăng nhập email / Google / Facebook, F5, chờ 20 phút rồi thao tác, đăng xuất (Chrome + Safari iPhone); `curl -sI https://api.vitale.com.vn/api/v1/collections | grep -i strict` và `curl -sI https://vitale.com.vn/ | grep -i strict` ⇒ `max-age=86400`. Sau 7 ngày ổn định giao agent nâng HSTS lên 1 năm. Bản xem trước `*.workers.dev` không đăng nhập được nữa (chấp nhận theo plan).
- Effort đề xuất cho task kế tiếp: M


## TASK-V4-07 — TTS bắt đăng nhập, trần ký tự, câu cố định dùng MP3 làm sẵn — ✅
- Ngày: 2026-10-15
- Commit: `99bd8e7` (BE) + commit `feat(chat): V4-07 …` (FE, hash ghi ở mục task kế tiếp); `8f50543` sửa LESSONS (L-016)
- File đã sửa / tạo: BE `ChatController.TextToSpeech` (401 `TTS_LOGIN_REQUIRED`; `TryAddTtsCharsAsync` người rồi hệ thống, hệ thống vượt ⇒ hoàn phần người; 429 `TTS_BUDGET_EXHAUSTED` `details{scope,resetAt}`), `ChatDailyUsage.TtsChars` + migration `AddTtsChars` (1 cột), `ChatDailyUsageRepository`, `.env.example`, TẠO `TtsBudgetTests` (6). FE TẠO `lib/speechChunks.ts`, `content/staticSpeech.ts` (sinh), `scripts/gen-static-tts.ts`, `public/audio/tts/*.mp3` (34 file, 2,9 MB), `content/__tests__/staticSpeech.test.ts`; sửa `lib/tts.ts`, `CompanionChatOverlay.tsx` (`VoiceLimitNote`), locale `chat.voiceLimit`, `tts.test.ts`.
- Kiểm chứng: `dotnet test --filter TtsBudget` | 6/6 PASS · `npm test -- tts staticSpeech` | 30/30 PASS (staticSpeech FAIL trước khi chạy script — đúng dự kiến) · `verify.ps1` | PASS (619 backend, 519 jest, 0 tsc)
- Lệch so với task:
  - Đoạn chỉ có thẻ action hoặc dòng "Nguồn:/Source:" (server trả 204) ghi vào bảng với giá trị `""` ⇒ khách không gọi `/chat/tts` cho đoạn đó (nếu không, tab Network vẫn có `/chat/tts` — trái mục Kiểm chứng tay). 7 đoạn như vậy.
  - Dòng báo hết lượt giọng đặt ở cuối, trong bong bóng câu trả lời.
  - `ForSpeech` tự thêm dấu chấm cuối câu ⇒ test dùng văn bản kết thúc bằng "." để đếm đúng ký tự.
  - Script chạy bằng tài khoản production của chủ dự án (mật khẩu `dev@vitale.vn` trên production khác bản dev).
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy **FE trước** ⇒ Neon tạo nhánh sao lưu ⇒ migration `AddTtsChars` ⇒ BE, đặt `TTS_DAILY_CHARS_PER_USER=20000`, `TTS_GLOBAL_DAILY_CHARS=300000` trên Cloud Run. Sau deploy: `curl -s -o /dev/null -w "%{http_code}" -X POST https://api.vitale.com.vn/api/v1/chat/tts -H "Content-Type: application/json" -d '{"text":"Xin chào"}'` ⇒ `401`; khách bấm 3 chip demo + chạm 2 chấm vàng ⇒ có giọng, tab Network không có `/chat/tts`.
- Effort đề xuất cho task kế tiếp: xem V4-08

## TASK-V4-06 — Chỉ tạo traveler ẩn danh khi cần + dọn traveler rác — ✅
- Ngày: 2026-10-15
- Commit: commit `fix(api): V4-06 …` (hash ghi ở mục task kế tiếp)
- Bước 0 (báo cáo 15/10, chủ dự án trả lời "Tiếp đi" = duyệt 2 đề xuất): 6 bảng có FK `ON DELETE CASCADE` (`chat_sessions`, `refresh_tokens`, `checkin_records`, `chat_quota_usage`, `premium_subscriptions`, `chat_ip_accounts`) + 10 cột không FK (`customer_requests`, `stamps`, `chat_daily_usage`, `traveler_vouchers` `.traveler_id`; `doll_tokens`, `xp_transactions`, `user_gamification_profiles`, `user_stamps`, `user_badges` `.user_id`; `doll_token_events.actor_traveler_id`) — đều chặn xoá. **Không tính** `analytics_events.traveler_id` (giữ 90 ngày) và `app_error_logs.actor` (chữ trong nhật ký, giữ 30 ngày).
- File đã sửa / tạo: `WebApi/Middleware/AnonymousIdentityMiddleware.cs` (chỉ đọc cookie; tách `HasJwt`, `WriteSessionCookie`), `WebApi/Controllers/BaseController.cs` (`CurrentTraveler` = (a) JWT → (b) cookie → (c) không gửi JWT ⇒ tạo traveler + cookie → (d) 401; `TryGetTraveler` không tạo mới), `Infrastructure/Services/MaintenanceCleanupService.cs` (`DeleteEmptyAnonymousTravelersSql`, đếm vào log), `WebApi/Controllers/AuthController.cs` (`GetProfile`: khách chưa có phiên ⇒ hồ sơ khách `id: null`, không tạo traveler; có JWT hỏng vẫn 401), TẠO `WebApi.IntegrationTests/AnonymousTravelerTests.cs`
- Kiểm chứng: test mới khi chưa sửa | 4 FAIL (collections / 404 / profile đặt cookie; dọn không xoá) + 4 PASS (hành vi phải giữ) · `dotnet test --filter AnonymousTraveler` | 8/8 PASS · `verify.ps1` | PASS (613 backend, 495 jest, 0 tsc) — không test cũ nào giả định "mọi request đều có cookie"
- Lệch so với task:
  - `GetProfile` sửa thêm (chủ dự án duyệt 15/10): FE gọi `/auth/profile` mỗi lần tải trang ⇒ nếu không sửa thì khách nào mở trang cũng sinh traveler.
  - Cột thật là `"IsAnonymous"` (plan ghi `is_anonymous`) ⇒ SQL dùng `t."IsAnonymous"` (FINDINGS V4-006).
  - Test dọn dùng `chat_daily_usage` làm ví dụ bảng không FK (ngoài `checkin_records` có FK).
- FINDINGS mới: V4-006
- Việc chủ dự án phải làm tay: deploy BE; Neon → Branches → tạo nhánh sao lưu; đếm trước `select count(*) from travelers where "IsAnonymous" and linked_account_id is null and created_at < now() - interval '30 days';` (lưu ý tên cột `"IsAnonymous"` có ngoặc kép, plan ghi sai); dọn tự chạy ở lần đo sức khoẻ kế tiếp khi lần dọn trước > 24 giờ (muốn ngay: Actions → health-snapshot → Run workflow); đếm lại, báo số dòng đã xoá. Sau deploy: `curl -sI https://api.vitale.com.vn/api/v1/collections` ⇒ không có `set-cookie`, `cache-control: public, max-age=60`.
- Effort đề xuất cho task kế tiếp: M (V4-07 có Bước 9 — dừng chờ chủ dự án chạy script MP3)

## TASK-V4-05 — Thẻ "Hỏi Nàng Tấm" cho câu chờ, lưu 24 giờ — ✅
- Ngày: 2026-10-15
- Commit: `7efe46f`
- File đã sửa / tạo: `frontend/src/lib/pendingChat.ts` (localStorage, 24 giờ, chuyển key cũ từ sessionStorage, `subscribePendingChat`), `lib/__tests__/pendingChat.test.ts` (viết lại — file đã có), `context/ChatContext.tsx` (bỏ effect tự gửi; `pendingQuestion`, `askPendingQuestion`, `dismissPendingQuestion`; `sendMessage` trả `Promise<boolean>` — true khi có chữ trả lời đầu tiên / trả lời xong / nhánh demo), TẠO `components/Chat/PendingQuestionCard.tsx` + `__tests__/PendingQuestionCard.test.tsx`, `CompanionPanel.tsx` (thẻ trên ô nhập; khách ⇒ điền sẵn ô nhập), `CompanionChatOverlay.tsx` (chỉ sửa kiểu ép `Record<string, unknown>` — tsc lỗi khi `chat` có object con `pending`), `CompanionInput.tsx` (chỉ chú thích), `Canvas.tsx` (`clearPendingChat()` khi đăng xuất), `locales/{en,vi}.ts` (`chat.pending.*`), `e2e/chat-guest.spec.ts`
- Kiểm chứng: Jest mới khi chưa sửa | 4 FAIL (pendingChat) + thiếu module (card) · `npm test -- pendingChat PendingQuestionCard ChatContext` | 12/12 PASS · `npx jest src/components/Chat` | 146/146 · tsc | 0 · `npx playwright test e2e/chat-guest.spec.ts --workers=1` | chromium / firefox / Mobile Chrome 9/9 PASS; webkit + Mobile Safari 5 FAIL (click treo — có từ trước, xem V4-005) · `verify.ps1` | PASS
- Lệch so với task:
  - E2E **giả lập API** bằng `page.route` (như các test sẵn có trong file) thay vì đăng nhập thật `dev@vitale.vn`: không gọi AI / TTS thật, không cần backend chạy; `/chat/tts` trả `public/audio/greeting-vi.mp3`. Thêm mock `/chat/quota` vào `mockGuest` — test cũ trước đây cần backend thật mới biết là khách.
  - `pendingChat.test.ts` đã có (task ghi TẠO) ⇒ viết lại.
  - Ca ngách: 7, 8, 11, 12 có test Jest; 1, 3, 6, 9 theo thiết kế (localStorage 24 giờ, đọc lại khi mode đổi, đăng xuất xoá, khách ⇒ `initialValue`); 2, 4, 5, 10, 13 cần thử tay.
- FINDINGS mới: V4-005 (WebKit click treo trên màn Nàng Tấm)
- Việc chủ dự án phải làm tay: deploy FE; thử tay iPhone Safari + Chrome Android ca 1 (gõ câu, đóng tab, đăng nhập lại ⇒ thẻ, bấm Hỏi có giọng), 5 (hết lượt ⇒ modal, câu còn), 7 (2 tab).
- Effort đề xuất cho task kế tiếp: M (V4-06 có Bước 0 — dừng báo cáo)

## TASK-V4-04 — Mỗi câu hỏi trừ đúng 1 lượt — ✅
- Ngày: 2026-10-15
- Commit: `7951a78`
- File đã sửa / tạo: `backend/Infrastructure/Services/ChatQuotaService.cs` (`Compute` theo `DailyCount`, `TryReserveAsync(…, limit, …)`, `RecordTokensAsync` chỉnh token thật, chú thích đầu file, **mặc định `CHAT_MEMBER_DAILY_LIMIT` 5 → 3**), `Infrastructure/Repositories/ChatQuotaUsageRepository.cs` (`limitQuestions`, `daily_count <`, bỏ chú thích `ponytail:` cũ), `Application/Interfaces/Repositories/IChatQuotaUsageRepository.cs`, `.env.example`, `docker-compose.yml` (mặc định dev 3), TẠO `WebApi.IntegrationTests/ChatQuotaPerQuestionTests.cs`, sửa `ChatLimitsTests.cs` (`LongAnswers_CostMoreUnits` ⇒ `LongAnswers_StillCostOneUnitEach`), `Repositories/ChatQuotaUsageRepositoryTests.cs` (đối số hạn mức token ⇒ số câu, assertion giữ nguyên)
- Kiểm chứng: test mới khi chưa sửa | 5/5 FAIL (limit 5, used 6) · `dotnet test --filter "ChatQuota|ChatLimits"` | 24/24 PASS (+10 Domain) · `verify.ps1` | PASS
- Lệch so với task (chủ dự án chốt 15/10):
  - **Tài khoản thường 3 câu / 24 giờ** (task ghi 5): đổi mặc định trong code + `.env.example` + `docker-compose.yml`. Test mới dùng mặc định sản phẩm (3 / 30), không ghim env.
  - Sửa 2 file test ngoài phạm vi (đã duyệt): `LongAnswers_CostMoreUnits` khẳng định quy tắc cũ ⇒ viết lại thành `LongAnswers_StillCostOneUnitEach` (ghim 3 câu, câu 4 bị 403); `ChatQuotaUsageRepositoryTests` truyền hạn mức theo số câu.
  - `RecordTokensAsync`: `tokens > 0 && tokens != Reserved` (0 = provider không báo ⇒ giữ mức ước lượng, khớp dòng ngân sách hệ thống).
- FINDINGS mới: V4-004 (modal hết lượt ghi cứng "50 câu" cho chủ búp bê, mặc định là 30)
- Việc chủ dự án phải làm tay: deploy BE. Kiểm biến Cloud Run: `gcloud run services describe vitale-api --region asia-southeast1 --format=yaml | grep -A1 "name: CHAT_"` — có `CHAT_MEMBER_DAILY_LIMIT` thì phải đặt **3** (`gcloud run services update vitale-api --region asia-southeast1 --update-env-vars CHAT_MEMBER_DAILY_LIMIT=3`), không có thì mặc định đã là 3. Thử tay: tài khoản thường hỏi 1 câu dài ⇒ đồng hồ "1 / 3".
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-03 — Thông báo lỗi đăng nhập/đăng ký EN/VI + gửi lại email xác minh — ✅
- Ngày: 2026-10-15
- Commit: `5797de5`
- File đã sửa / tạo: TẠO `frontend/src/lib/authErrors.ts` (+ `__tests__/authErrors.test.ts`), TẠO `frontend/src/components/auth/PasswordChecklist.tsx`, TẠO `frontend/src/components/__tests__/AuthScreen.test.tsx`; sửa `AuthScreen.tsx`, `ProfileScreen.tsx`, `app/auth/{callback,forgot-password,reset-password,verify-email}/page.tsx`, `callback/__tests__/page.test.tsx`, `lib/__tests__/passwordPolicy.test.ts`, `lib/locales/{en,vi}.ts` (khối `authErrors`, `auth.maxChars`, chuỗi OAuth theo bảng V4-03, bỏ `authMsg.backToLogin` trùng ⇒ dùng `auth.backToLogin`); BE `AuthController.Register` (2 mã `AUTH_EMAIL_INVALID` / `AUTH_EMAIL_DOMAIN_INVALID`), `AuthFlowTests.cs` (test email tạm thời)
- Kiểm chứng: test BE mới khi chưa sửa | FAIL (`VALIDATION_ERROR`) → PASS (AuthFlowTests 7/7) · Jest AuthScreen khi chưa sửa | 3/3 FAIL → PASS · `npm test -- authErrors passwordPolicy AuthScreen` | 37/37 PASS · tsc | 0 · eslint | 0 lỗi (6 cảnh báo có từ trước) · `verify.ps1` | PASS (487 jest)
- Lệch so với task (chủ dự án duyệt 15/10):
  - `lib/passwordPolicy.ts` **đã có** từ TASK-21 (`checkPassword` trả object, có test, `reset-password` đã hiện checklist + chặn gửi) ⇒ giữ nguyên API và khoá `t.auth.minChars/upperCase/…`, chỉ thêm `t.auth.maxChars`; thêm ca của task vào test cũ. Tách checklist thành `PasswordChecklist.tsx` (file ngoài phạm vi) dùng chung cho đăng ký / đặt lại / đổi mật khẩu.
  - Đổi mật khẩu: `AUTH_INVALID_CREDENTIALS` hiện "Mật khẩu hiện tại không đúng." (khoá `authErrors.CURRENT_PASSWORD_WRONG`) thay vì "Email hoặc mật khẩu không đúng".
  - `reset-password`: 400 `VALIDATION_ERROR` hiện câu theo trường thay vì màn "link hết hạn" (400 khác vẫn như cũ).
  - Mã OAuth chữ thường lạ ⇒ câu chung của Google/Facebook; mã chữ hoa lạ / 5xx ⇒ câu chung mục 1.4.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy BE + FE; thử tay `/en/login` và `/vi/login`: sai mật khẩu, chưa xác minh (bấm gửi lại), email đã có, mật khẩu yếu khi đăng ký, tắt mạng.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-02 — Sửa luồng OAuth — ✅
- Ngày: 2026-10-15
- Commit: `067db65`
- File đã sửa / tạo: `Domain/Entities/PassportAccount.cs` (`ClaimByOAuth`), TẠO `Application/Interfaces/Services/IOAuthSignInService.cs` (+ record `OAuthIdentity`), TẠO `Infrastructure/Services/OAuthSignInService.cs`, `WebApi/Controllers/AuthController.cs` (`Login(provider)` chỉ nhận Google/Facebook, `Callback` gọi service + `SignOutAsync` scheme Cookies, `ClearAuthCookies` xoá `.AspNetCore.Cookies`, `MigrateAnonymousDataAsync` chuyển nguyên văn sang service), `WebApi/Program.cs` (DI + map `email_verified`), TẠO `WebApi.IntegrationTests/OAuthSignInTests.cs`, `frontend/src/app/auth/callback/page.tsx` + TẠO `__tests__/page.test.tsx`, `frontend/src/lib/locales/{en,vi}.ts` (`authMsg.oauthErrors.*`, `authMsg.backToLogin`)
- Kiểm chứng: test mới khi chưa cài đặt | 7/7 FAIL (500 / NotImplemented), Jest 2/2 FAIL · `dotnet test --filter "OAuthSignIn|AuthFlowTests"` | 13/13 PASS · `npx jest src/app/auth/callback` | 2/2 PASS · eslint | sạch · `verify.ps1` | PASS (459 jest, 0 tsc, 0 backend fail)
- Lệch so với task (chủ dự án duyệt 15/10):
  - Chọn traveler dùng **1 quy tắc chung** cho mọi nhánh (như đăng nhập email): tài khoản đã có traveler ⇒ dùng nó (traveler hiện tại ẩn danh thì chuyển dữ liệu sang); chưa có ⇒ gắn traveler hiện tại nếu ẩn danh, không thì tạo mới. Sửa thêm 2 lỗi plan không nhắc: (a) máy đang là A đăng nhập OAuth tài khoản B **đã có** ⇒ trước đây phiên vẫn là traveler của A; (c) tài khoản email đã xác minh có traveler riêng ⇒ trước đây bị gắn thêm traveler thứ 2. Thêm 2 test: `SignedInAsA_ThenOAuthExistingAccountB_GetsTravelerOfB`, `VerifiedEmailAccount_WithoutProvider_KeepsPassword_AndReusesItsTraveler`.
  - Thu hồi phiên trong service làm bằng `IRefreshTokenRepository.RevokeAllForTravelerAsync` (cùng cách `AccountSessionRevoker`) vì `Infrastructure` không tham chiếu được lớp đó ở `WebApi`.
  - Test 6 kiểm `Location` kết thúc bằng `/auth/callback?error=auth_failed`, status 302.
- FINDINGS mới: V4-003 (`/auth/link-account` không tồn tại, trang `auth/facebook/callback` là code chết)
- Việc chủ dự án phải làm tay: deploy BE + FE; trên production thử đăng nhập Google, Facebook; đăng xuất rồi mở `https://api.vitale.com.vn/api/v1/auth/callback` ⇒ phải ra `error=auth_failed`.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-01 — Đặt lại mật khẩu thu hồi mọi phiên — ✅
- Ngày: 2026-10-15
- Commit: `ae49659`
- File đã sửa: `backend/WebApi/Controllers/AuthController.cs` (1 dòng `RevokeAllAsync` sau `UpdateAsync`), `backend/WebApi.IntegrationTests/AuthFlowTests.cs` (test `ResetPassword_RevokesAllSessions`)
- Kiểm chứng: test mới khi chưa sửa | FAIL (refresh cũ 200) · `dotnet test --filter AuthFlowTests` | 6/6 PASS · `verify.ps1` | PASS (591+1 backend, 457 jest, 0 tsc)
- Lệch so với task: test sinh token đặt lại bằng `GeneratePasswordResetToken()` trong DB thay vì gọi `forgot-password` — endpoint đó giới hạn 5 lần/10 phút/IP, dùng chung bộ đếm với `LoadHardeningTests` ⇒ 429 khi chạy cả bộ.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy backend như thường.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-00 — Workflow sức khoẻ gọi thẳng API, 12 giờ/lần — ✅ (chờ push)
- Ngày: 2026-10-15
- Commit: `01fbf61`
- File đã sửa: `.github/workflows/health-snapshot.yml` (đã sửa sẵn từ trước, chỉ kiểm)
- Kiểm chứng: `git diff` đúng 3 chỗ (chú thích, cron `17 */12 * * *`, URL `api.vitale.com.vn`) | khớp · `grep -nP '[^\x00-\x7F]'` | rỗng
- Lệch so với task: không
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: mục G `00-KIEM-KE-VA-KE-HOACH.md` (đặt `HEALTH_SNAPSHOT_SECRET` ở Cloud Run + GitHub, kèm `--max-instances=1`) → push → Actions → health-snapshot → Run workflow
- Effort đề xuất cho task kế tiếp: L
