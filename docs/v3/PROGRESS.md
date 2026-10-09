# PROGRESS — v3

## Mẫu (thêm một mục cho mỗi task, mới nhất ở TRÊN)
```markdown
## TASK-V3-xx — <tên> — ✅ / ⏸️ / ❌
- Ngày:
- Commit: <hash>
- File đã sửa / tạo / xoá:
- Kiểm chứng: (bảng lệnh | kết quả thật)
- Lệch so với task + lý do:
- FINDINGS mới:
- Việc chủ dự án phải làm tay:
- Effort đề xuất cho task kế tiếp:
```

| Task | Trạng thái | Commit |
|---|---|---|
| V3-00 | ✅ | b3c11c4 |
| V3-01 | ✅ | 6286b25 |
| V3-02 | ✅ | b9277bb |
| V3-03 | ✅ | 824d192 |
| V3-04 | ✅ code — chờ chủ dự án chuyển đổi | 23760da, 2422c84 |
| V3-05 | ✅ | (commit V3-05) |

## TASK-V3-23 — Kiểm tra tổng đợt 3 — ✅
- Ngày: 2026-10-10
- Commit: xem `git log --grep "V3-23"`
- File: tạo `docs/v3/V3-23-REPORT.md`, `backend/WebApi.IntegrationTests/CheckinStampFlowTests.cs`; sửa `frontend/src/app/layout.tsx`, `components/journey/JourneySections.tsx`, `components/AvatarRenderer.tsx`, `components/Chat/{ChatHistoryDrawer,GuestDemo,CompanionChatOverlay,CompanionPanel}.tsx` (+ test), `components/admin/Drawer.tsx`, `e2e/chat-guest.spec.ts`, `FINDINGS.md`.
- Kiểm chứng: bảng 10 mục trong `V3-23-REPORT.md` — e2e chromium 58/58; Lighthouse a11y mobile 5 trang = 100; verify.ps1 (xem dòng dưới).
  | verify.ps1 | PASS — build 0 lỗi; BE 562/562; tsc 0; jest 391/391 |
- Lệch / quyết định:
  - Mục 3 (quét mã lô 01 thật) chỉ kiểm được ở mức code: lô 01 ký bằng secret production, DB local không có lô ⇒ chủ dự án quét sau khi nhập.
  - Mục 6 kiểm bằng integration test mới thay cho DevTools Sensors (DB dev không có điểm published).
  - Chỉ chạy e2e project Chromium.
  - Backend dev chạy với `STAFF_SECRET_KEY` tạm cho tiến trình (`.env` local thiếu) — không sửa file `.env`.
- FINDINGS: V3-024 ✅, V3-013 ✅; V3-002/018/019/020/023 👀 kèm việc tiếp; mới V3-025.
- Việc chủ dự án: mục "Việc chủ dự án làm tay" cuối `V3-23-REPORT.md`.
- Effort task kế: hết plan v3.

## TASK-V3-22 — Kiểm thử tải — ✅
- Ngày: 2026-10-09
- Commit: xem `git log --grep "V3-22"`
- File: tạo `loadtest/` (`lib.js`, `smoke.js`, `load.js`, `spike.js`, `soak.js`, `abuse.js`, `slow_client.py`, `prepare-users.sh`, `seed-destinations.sql`, `README.md`), `backend/Infrastructure/Services/Providers/MockChatProvider.cs`, `backend/WebApi.IntegrationTests/LoadHardeningTests.cs`, `docs/v3/LOADTEST-REPORT.md`; xoá `loadtest.js`; sửa `ChatProviderChainBuilder.cs` (`AI_PROVIDER=mock`), `Program.cs` (Kestrel body 100 KB, rate limit register / forgot-password / resend-verification, thứ tự Serilog ↔ exception handler), `ExceptionHandlingMiddleware.cs` (`BadHttpRequestException` ⇒ 413/400, không ghi DB), `ContentController.cs` + `QrController.cs` (`[RequestSizeLimit]`), `ErrorLoggingTests.cs` (+1 test).
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | k6 load / spike / abuse / soak + slow client (1 vCPU 512 MiB, mock AI) | lần 2: 0 lỗi; spike 100 VU ≈ 356 RPS p95 71 ms; soak 30 phút RAM ổn định 194 MiB — chi tiết `LOADTEST-REPORT.md` |
  | abuse lần 2 | đăng ký 10 rồi 429; body 5 MB ⇒ 413; 401/429 log mức INF |
  | `test ! -e loadtest.js` | OK |
  | verify.ps1 | PASS — build 0 lỗi; BE 561/561; tsc 0; jest 390/390 |
- Lệch / quyết định:
  - Mock provider nhận cả môi trường `LoadTest` (không chỉ Development): Development bật log SQL ra console ⇒ làm sai số đo.
  - Thêm rate limit `forgot-password` + `resend-verification` (ngoài danh sách task): cùng lỗ hổng gửi email không giới hạn như register.
  - Sửa thứ tự middleware log (ngoài danh sách): lần 1 thấy mọi 401/429 bị log `ERR 500` + stack trace.
  - Test 413 viết dạng unit cho middleware — TestServer không áp `MaxRequestBodySize`; giới hạn thật đã kiểm bằng k6 + curl trên container.
  - DB tải = Postgres local, không phải Neon branch.
- FINDINGS mới: không.
- Việc chủ dự án: deploy BE; (tuỳ chọn) đồng ý chạy `smoke.js` lên production; giữ cấu hình Cloud Run theo §3 báo cáo.
- Effort task kế: V3-23 = M.

## TASK-V3-21 — Sức khoẻ hệ thống chi tiết — ✅
- Ngày: 2026-10-09
- Commit: xem `git log --grep "V3-21"`
- File: BE tạo `Domain/Entities/HealthSnapshot.cs` (+ `JobRun`, `HealthCounter`), migration `HealthSnapshots`, `Infrastructure/Services/Health/` (`HealthCore.cs` — interface, ngưỡng, `HealthLimits`, bộ đếm; `DatabaseProbes.cs` — Neon, MiniMax, Email, Bảo mật, Job; `ExternalProbes.cs` — Cloud Run, hạn mức free Cloud Run, Cloudflare, R2, Frontend; `HealthSnapshotService.cs`), `WebApi/Controllers/InternalHealthController.cs`, test `SystemHealthTests.cs` (13 unit + 2 integration); sửa `SystemController.cs` (`health/detail`, `health/snapshot`), `Program.cs` (DI, rate limit `/internal`, đếm 429), `SmtpEmailService.cs` + `IEmailService.cs` (đếm thư, mail cảnh báo), `IStorageService.cs` + `R2StorageService.cs` + `FakeStorage.cs` (`GetUsageAsync`), `ApplicationDbContext.cs`. FE tạo `app/admin/system/health/page.tsx`, `components/admin/system/HealthBoard.tsx`, `scripts/write-version.mjs`, `e2e/admin-health.spec.ts`; sửa `adminNav.ts` (+ test), `AdminSidebar.tsx`, `AdminDashboard.tsx` (link "Xem chi tiết"), `lib/adminReports.ts`, `package.json` (`build` ghi `public/version.json`), `.gitignore`. Tạo `.github/workflows/health-snapshot.yml`, `docs/v3/V3-21-HUONG-DAN-SUC-KHOE.md`.
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | verify.ps1 | PASS — build 0 lỗi; BE 559/559; tsc 0; jest 390/390 |
  | Unit: ngưỡng, ×5/×20, % free tier, Cloud Run với HTTP giả (5xx 10% + instance = max ⇒ đỏ), nguồn chưa cấu hình ⇒ "Chưa đo" không gọi HTTP | PASS |
  | DB sai connection string (unit, Postgres cổng 1) | thẻ Neon đỏ "Không kết nối được" |
  | Manager gọi `health/detail` / `health/snapshot` | 403; khách 401 |
  | `/internal/health/snapshot` thiếu / sai secret | 401; đúng ⇒ 200, có `job_runs` snapshot + dọn dẹp |
  | e2e `admin-health.spec.ts` | PASS — đỏ lên đầu, sparkline, Đo ngay; Manager không có menu. Ảnh `admin-health.png` |
  | `npm run build` | PASS, `out/version.json` có commit |
  | migrate.ps1 (DB dev) | áp `HealthSnapshots` OK |
- Lệch / quyết định:
  - Cloud Monitoring gọi REST + token metadata server (không thêm `Google.Cloud.Monitoring.V3`). vCPU/RAM mỗi instance lấy từ biến môi trường để tính free tier.
  - Đếm thư / 429 bằng bảng `health_counters` (Cloud Run về 0 instance ⇒ không đếm trong RAM được).
  - Job dọn dẹp 24 h cũng được kích từ job snapshot (timer trong process không chạy khi Cloud Run tắt về 0).
  - Cloudflare GraphQL (`pagesFunctionsInvocationsAdaptiveGroups`, `httpRequestsAdaptiveGroups`) **chưa thử trên tài khoản thật** — sai tên trường ⇒ thẻ hiện "Không đo được: …", không làm hỏng các thẻ khác.
  - DB chết: `/health` 503 (V3-03); trang admin mở được nhưng chỉ báo lỗi (phiên nhân viên nằm trong DB); job đo lỗi ⇒ GitHub báo workflow failed — không có mail từ app.
  - .NET: chỉ instance đang trả lời trang (đo trực tiếp, không lưu snapshot); "lỗi/phút" là toàn hệ thống (`app_error_logs`).
- FINDINGS mới: không.
- Việc chủ dự án: làm theo `docs/v3/V3-21-HUONG-DAN-SUC-KHOE.md` (biến môi trường, `roles/monitoring.viewer`, GitHub Secret, token Cloudflare chỉ đọc); deploy BE (migration `HealthSnapshots`) + FE.
- Effort task kế: V3-22 = M.

## TASK-V3-20 — Test phiếu yêu cầu end-to-end — ✅
- Ngày: 2026-10-09
- Commit: xem `git log --grep "V3-20"`
- File: tạo `WebApi.IntegrationTests/RequestsE2eMatrixTests.cs` (8), `frontend/e2e/requests-matrix.spec.ts` (4). Sửa nhỏ: `RequestsController.cs` (SMTP lỗi ⇒ ghi `app_error_logs` `REQUEST_EMAIL_FAILED`), `AdminRequestsController.cs` + `app/admin/requests/page.tsx` (lọc ngày `from`/`to` — ma trận yêu cầu, trước chưa có).
- Ma trận:
  | # | Kịch bản | Kết quả | Test |
  |---|---|---|---|
  | 1 | 4 loại: đúng loại + trường riêng, mã `VT-XXXXXX`, email đúng ngôn ngữ, đúng hàng đợi | PASS | `M1_…` + `RequestsTests.Create_Order_Ok` |
  | 2 | Khách đăng nhập gửi ⇒ gắn traveler, hiện "Phiếu của tôi" | PASS | `M2_…` |
  | 3 | Danh sách: phân trang, lọc loại/trạng thái/ngày, tìm email/mã | PASS (sau khi thêm lọc ngày) | `M3_…`, e2e `#3` |
  | 4 | Nhận, đổi trạng thái, ghi chú, lịch sử ai/khi nào; luồng sai bị chặn | PASS | `M4_…`, `RequestsTests.InvalidTransition_409…` |
  | 5 | Manager không thấy AccountSupport; Admin không thấy Order; khách B không thấy phiếu A | PASS | `RequestsTests.Manager_…404`, `M5_…`, `M2_…` |
  | 6 | `<img onerror>` hiện dạng chữ; quá dài ⇒ 400 | PASS | `M6_…`, e2e `#6`, `RequestsTests.EmailBody_IsHtmlEncoded` |
  | 7 | 6 phiếu/10 phút ⇒ 429; bấm Gửi 5 lần ⇒ 1 phiếu | PASS | `RequestsTests.RateLimit_…`, e2e `#7` ×2 |
  | 8 | SMTP lỗi ⇒ vẫn lưu, khách thấy thành công, có `app_error_logs` | PASS (sau khi sửa — trước chỉ ghi logger) | `M8_…` |
  | 9 | Phiếu > 24 h chưa nhận ⇒ dashboard | PASS | `M9_…`, e2e `admin-insights` |
- Kiểm chứng: verify.ps1 PASS (build 0 lỗi; BE 544/544; tsc 0; jest 390/390); 8/8 integration; 4/4 e2e.
- Lệch so với task:
  - Giới hạn nội dung thật là **4000** ký tự (form + server cùng số) ⇒ test 4001 ⇒ 400, không phải 2001.
  - Không dùng Mailpit — dùng `IEmailService` giả có sẵn trong test (dựng từ template thật).
  - "Khách A đổi id trên URL/API xem phiếu B": không có API công khai xem phiếu theo id; "Phiếu của tôi" chỉ trả phiếu của mình ⇒ kiểm theo cách đó.
- FINDINGS mới: không.
- Việc chủ dự án: không.
- Effort task kế: V3-21 = M.

## TASK-V3-19 — Thống kê có tác dụng — ✅
- Ngày: 2026-10-09
- Commit: xem `git log --grep "V3-19"`
- File: BE tạo `Domain/Entities/AnalyticsEvent.cs`, migration `AnalyticsEvents`, `WebApi/Controllers/EventsController.cs`; sửa `ApplicationDbContext.cs`, `ReportsController.cs` (`GET insights`), `Program.cs` (rate limit `/events`), `MaintenanceCleanupService.cs` (dọn sự kiện > 90 ngày), test `ReportsAndSystemTests` (+1). FE tạo `lib/analytics.ts` (+ test), `e2e/admin-insights.spec.ts`; sửa `adminReports.ts`, `ManagerDashboard.tsx` (6 nhóm), gắn sự kiện ở `CompanionPanel`, `GuestDemo`, `AuthContext` (login 1 lần/phiên), `PendingClaimRunner` (unlock), `ChatContext` (chat_message + mode), `DestinationPopup`, `LocationTab` (checkin_attempt + lý do). Tạo `scripts/report-crosscheck.sql` (chỉ đọc).
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | verify.ps1 | PASS — build 0 lỗi; BE 536/536; tsc 0; jest 390/390 |
  | `POST /events` tên lạ | 400; hợp lệ ⇒ 204, khoá props lạ bị bỏ (integration test) |
  | `insights` | có 5 bước phễu, 30 ngày chat, lý do từ chối `TOO_FAR` đếm đúng (integration test) |
  | e2e `admin-insights.spec.ts` | PASS — 6 nhóm, link phiếu quá hạn `/admin/requests?id=…`; ảnh `admin-insights.png` |
  | migrate.ps1 (DB dev) + `report-crosscheck.sql` | áp `AnalyticsEvents` OK; SQL chạy được (DB dev rỗng ⇒ 0 dòng) |
- Lệch / quyết định:
  - Không viết script seed 90 ngày giả vào DB dev; đối chiếu số bằng integration test (Postgres thật) + `report-crosscheck.sql` để chủ dự án chạy trên production (chỉ đọc). Chưa đo "tải < 1,5 s" với dữ liệu lớn — truy vấn kéo sự kiện của khoảng ngày về RAM (ghi `ponytail:` trong code).
  - `chat_daily_usage` chỉ còn dòng tổng ⇒ câu hỏi/ngày tách theo `mode` lấy từ sự kiện `chat_message`; token/ngày từ dòng tổng so với `CHAT_GLOBAL_DAILY_TOKENS`.
  - "login" = phiên có tài khoản đăng nhập (gửi 1 lần/phiên tab), không chỉ lúc bấm đăng nhập.
  - Bỏ ô "Người dùng mới" khỏi dashboard (endpoint `overview` vẫn trả).
  - Số phễu chỉ có từ lúc deploy bản này (không có dữ liệu cũ).
- FINDINGS mới: không.
- Việc chủ dự án: deploy BE (migration `AnalyticsEvents`) + FE; sau vài ngày mở Tổng quan kiểm phễu; tuỳ chọn chạy `scripts/report-crosscheck.sql` trên production (chỉ đọc).
- Effort task kế: V3-20 = M.

## TASK-V3-18 (+ nhập JSON của V3-11) — Admin: khu vực 34 tỉnh, điểm đến, tọa độ, GPS — ✅
- Ngày: 2026-10-08
- Commit: xem `git log --grep "V3-18"`
- Lý do làm sớm: chủ dự án duyệt giọng văn 5 bài mẫu V3-11 và muốn quản lý điểm đến trong admin.
- File: BE tạo `Domain/Constants/Provinces.cs` (34 tỉnh Bắc → Nam), `Application/DTOs/Admin/DestinationImportDtos.cs`, `WebApi/Services/CommonsImageClient.cs`, migration `CheckpointSlug`, test `DestinationImportTests` (3); sửa `Checkpoint.cs` (`Slug`, `UpdateCoordinates`), `ApplicationDbContext.cs`, `PatchCheckpointRequest.cs`, `ContentController.cs` (lọc, chi tiết, import, sync-provinces), `Program.cs`. FE tạo `components/admin/content/` (`CheckpointForm`, `CheckpointImages`, `CoordinateInput`, `GpsCheckButton`, `ReorderList`, `parseCoordinates` + test 13); viết lại `app/admin/checkpoints/page.tsx`; sửa `app/admin/regions/page.tsx`, `lib/adminCheckpoints.ts`. Tạo `scripts/audit-locations.sql`.
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | verify.ps1 | PASS — build 0 lỗi; BE 531/531; tsc 0; jest 371/371 |
  | `parseCoordinates.test.ts` | 13 PASS (`@lat,lng,17z`, `?q=`, `!3d!4d`, `query=`, "lat, lng", ngoài VN, rác) |
  | `DestinationImportTests` | nhập ⇒ nhập lại bị bỏ qua; đồng bộ 34 tỉnh idempotent; chi tiết có ảnh; PATCH tọa độ thiếu 1 trường ⇒ 400 |
  | eslint (file đã sửa) | 0 lỗi |
  | migrate.ps1 (DB dev) | áp `CheckpointSlug` OK |
  | `audit-locations.sql` (DB dev) | 0 khu vực; 32 điểm seed thiếu tỉnh + ảnh + câu chuyện, 13 thiếu tên VI; 0 tọa độ sai khung; `sort_order` trùng (cả 32 = 0) — xem V3-023 |
- Lệch / quyết định:
  - Trang Khu vực: bỏ nút "Thêm khu vực" tự do và "Sync từ dữ liệu cũ" (endpoint vẫn giữ) ⇒ chỉ còn "Đồng bộ 34 tỉnh"; khu vực không có mã tỉnh hiện nhãn "ngoài 34 tỉnh". Vẫn sửa / bật tắt / xoá được.
  - Sắp xếp: chỉ bật khi lọc đúng 1 tỉnh, gửi cả danh sách trong 1 request ⇒ không trùng `sort_order`. Kéo-thả + nút ↑↓.
  - "Xem trước như khách": làm sau V3-12 (commit riêng) — nút trong form sửa điểm đến mở `DestinationPopup` toàn màn hình với bản đã lưu, đổi VI/EN, chế độ khách (không check-in).
  - Lọc "miền" chưa có (dùng lọc tỉnh) — 34 tỉnh đã xếp Bắc → Nam.
  - `checkinPointNote` trong JSON chưa lưu (không có cột) — chỉ dùng khi biên tập.
  - Nhập JSON: chỉ nhận ảnh Wikimedia Commons (server tự tải ảnh 1600/480 px lên R2); ảnh nguồn khác ⇒ báo lỗi, tải tay ở tab Ảnh.
  - Kéo-thả + F5 thủ công trên trình duyệt chưa làm — test API reorder đã có ở V3-10.
- Việc chủ dự án: deploy BE (migration `CheckpointSlug`) + FE; vào `/admin/regions` bấm "Đồng bộ 34 tỉnh"; `/admin/checkpoints` ⇒ "Nhập JSON" chọn 5 file trong `content/destinations/*/` ⇒ kiểm nội dung + ảnh ⇒ bấm Công khai từng điểm; chạy `audit-locations.sql` trên production (chỉ đọc) nếu muốn biết dữ liệu cũ.

## TASK-V3-17 — SEO kỹ thuật — ✅
- Ngày: 2026-10-09
- Đã làm: `lib/seo.ts` (`SITE_URL`, `screenSeo` ⇒ tiêu đề + mô tả từ locales `seo.*`, canonical, hreflang en/vi/x-default, Open Graph + Twitter với ảnh `public/og/vitale-og.jpg` 1200×630 ghép bằng sharp có sẵn từ ảnh thật — nền sen + ảnh sản phẩm Nàng Tấm + logo; trang đăng nhập / tài khoản `noindex`; `fetchAtBuild` gọi API lúc build, lỗi/timeout 5 s ⇒ bỏ qua); `app/[lang]/meta.ts` dùng `screenSeo`; root layout `metadataBase`; `app/sitemap.ts` (5 màn × 2 ngôn ngữ + hreflang + chi tiết búp bê `?doll=` khi API gọi được) và `app/robots.ts` (chặn `/admin`, `/{lang}/account`, `/{lang}/login`, `/scan`, `/auth/`), cả hai `force-static`; `components/seo/JsonLd.tsx` (`JSON.stringify` + thoát `<`): `Organization` (logo, email, phone, `sameAs` Facebook/TikTok) + `WebSite` ở `[lang]/layout`, `Product` mỗi búp bê ở `dolls/page.tsx` (không giá ⇒ không `offers`), `TouristAttraction` mỗi điểm đến công khai ở `discover/page.tsx`; trang gốc `/{lang}` có **h1 + đoạn giới thiệu + 2 link** (Khám phá / Búp bê) trong HTML tĩnh, ngay dưới khung chat; `public/_headers`: `*.pages.dev` ⇒ `X-Robots-Tag: noindex`, `/_next/static/*` ⇒ cache 1 năm immutable; `<html lang>` = `vi` cho `/vi/*` trước khi vẽ (script nội tuyến; HTML tĩnh của root layout chỉ ghi được 1 giá trị) + `suppressHydrationWarning` trên `<html>`.
- Kiểm chứng: `npm run build` xanh; `out/en/dolls.html` (static export không trailing slash — không phải `…/index.html` như plan ghi) `<title>` = "Handmade Vietnamese dolls in traditional dress | ViTale"; `out/vi/discover.html` có 3 thẻ `hrefLang` (en, vi, x-default — `grep -c` đếm theo dòng nên ra 2); `out/sitemap.xml`, `out/robots.txt` có; `out/vi.html` có h1 giới thiệu; `en/account.html` có `noindex`; jest 388/388 (thêm `lib/__tests__/seo.test.ts` kiểm độ dài tiêu đề ≤ 60 / mô tả ≤ 155 cả 2 ngôn ngữ + canonical/hreflang); e2e `routing` + `header` + `chat-guest` PASS; ảnh giới thiệu 1280 VI / 375 EN không tràn.
- Chưa làm được ở máy này: Lighthouse (không có Chrome DevTools tự động, không thêm package) và Rich Results Test ⇒ chủ dự án làm sau deploy theo `docs/v3/V3-17-HUONG-DAN-SEO.md`. JSON-LD `Product`/`TouristAttraction` chỉ sinh khi build gọi được API `https://…` (build CI production).
- **Việc chủ dự án**: Search Console + Bing (xác minh TXT trên Cloudflare, gửi sitemap) — xem `V3-17-HUONG-DAN-SEO.md`.

## TASK-V3-16 — Liên hệ: Facebook/TikTok, rà form — ✅
- Ngày: 2026-10-09
- Lệch trước khi sửa: chưa có Facebook/TikTok; mobile chỉ có khối thông tin nhỏ (không có nút gọi/email lớn); form không nằm trong `GlassCard`; gửi lỗi ⇒ `window.alert`; SĐT chỉ kiểm "không rỗng"; chip loại yêu cầu dùng emoji; viền focus xanh dương (lệch token).
- Đã làm: `lib/contactInfo.ts` thêm `CONTACT_FACEBOOK_URL`, `CONTACT_TIKTOK_URL` (E7) + `SOCIAL_LINKS` (link rỗng ⇒ không hiện); `components/ui/SocialIcons.tsx` (path Simple Icons CC0, đơn sắc `currentColor`); trang Liên hệ: mobile hàng 4 nút lớn Gọi · Email · Facebook · TikTok ở đầu, desktop 2 cột (thông tin trong `GlassCard` trái, form trong `GlassCard` phải); footer thêm 2 icon (vùng bấm 44 px, `aria-label` "… (mở tab mới)", `target=_blank rel="noopener noreferrer"`); form: chặn gửi 2 lần (`if (submitting) return` + nút "Đang gửi…"), lỗi gửi hiện dưới nút và giữ nguyên nội dung, SĐT nhận số quốc tế (`PHONE_RE`, lỗi riêng "ghi kèm mã nước"), icon lucide thay emoji, focus theo token hồng; nhãn EN "Email address" viết hoa.
- Kiểm chứng: `grep -rn "facebook.com/profile.php" frontend/src` ⇒ chỉ `contactInfo.ts`; jest PASS (thêm test SĐT quốc tế); `e2e/contact-request.spec.ts` 4/4 (thêm test gửi lỗi giữ nội dung + link mạng xã hội); ảnh 1280 VI / 375 EN, `scrollWidth` = viewport.

## TASK-V3-15 — Đồng bộ UI "bớt AI" — ✅ (4 commit)
- Ngày: 2026-10-09 · Chủ dự án dặn "hoàn thiện hết, check lại 1 thể" ⇒ không dừng gửi ảnh sau từng màn; ảnh chụp lưu cục bộ để báo cáo cuối.
### 1/4 Búp bê — `style(dolls): V3-15 …`
- Lệch so với checklist trước khi sửa: phụ đề "AI travel companion / Bạn đồng hành AI" (chữ "AI"); mũi tên ký tự ←/↓; lưới các búp bê khác cùng cỡ thẻ lớn; nút "Hỏi về nàng" đưa tới form câu hỏi (không phải đặt mua) và URL bị mất query; khối "How she talks" trùng với hướng dẫn mở khoá; danh sách đang tải chỉ hiện "…".
- Đã sửa: nút **"Liên hệ mua / Contact to buy"** ⇒ `/{lang}/contact?type=order&doll=<slug>` (Canvas giữ query; `ContactScreen` đọc `type`/`doll`; `applyAskAutoFill` điền loại Đặt mua + búp bê + câu "mình muốn đặt mua …"); búp bê khác hiện thẻ nhỏ (2 cột mobile / 4 cột desktop) dưới búp bê nổi bật; bỏ `HowSheTalks` ở trang danh sách (thay bằng `UnlockGuide`, vẫn giữ ở trang chi tiết vì có nút cuộn tới); icon lucide thay ←/↓ (vùng bấm 44 px); skeleton khi tải danh sách; phụ đề mới "A travel companion who talks with you / Bạn đồng hành biết trò chuyện" ở dữ liệu dự phòng + seeder.
- Kiểm chứng: jest PASS (thêm test Order trong `Canvas.test.tsx`); `e2e/dolls-order.spec.ts` (mới) + `contact-request.spec.ts` PASS; `showcase.spec.ts` test "lấy từ backend" cần backend chạy (không chạy được ở máy này — có từ trước); ảnh 1280 EN / 375 VI không tràn ngang.
### 2/4 Hồ sơ — `style(profile): V3-15 …`
- Lệch trước khi sửa: 1 cột, nền gradient hổ phách, ô nhập tự viết (không `NeuInput`), lỗi chung trên form, nút Lưu luôn bật, chữ "..." khi đang lưu, không có búp bê / hộ chiếu / phiên / phiếu / xoá tài khoản.
- Đã làm: 2 cột desktop / 1 cột mobile trong `GlassCard`; thẻ hồ sơ (avatar, tên, email, chọn ngôn ngữ) với `NeuInput`/`NeuSelect`, nhãn trên ô, lỗi dưới ô, **Lưu chỉ bật khi đổi tên**; Bảo mật: đổi mật khẩu + **"Đăng xuất mọi thiết bị"** (API mới `POST /auth/logout-all`); "Búp bê của tôi" (ảnh nhỏ + "Gặp trong 3D" ⇒ chọn búp bê rồi mở Trợ lý); lối tắt Hộ chiếu số; **"Phiếu yêu cầu của tôi"** + trạng thái (API mới `GET /me/requests`); **Xoá tài khoản**: gõ XÓA/DELETE ⇒ gửi phiếu Hỗ trợ tài khoản (nhân viên xoá trong 30 ngày — KHÔNG tự xoá dữ liệu ngay, đúng luật "xoá dữ liệu phải có người duyệt").
- Kiểm chứng: `ProfileEndpointsTests` 3/3 PASS; jest PASS; ảnh 1280 VI + 375 EN không tràn ngang.
- Quyết định: "phiên đăng nhập" làm dạng nút thu hồi tất cả (chưa liệt kê từng thiết bị — bảng refresh token không lưu tên thiết bị).

### 3/4 Màn chờ — `style(loading): V3-15 …`
- Lệch trước khi sửa: màn chờ trang là logo + thanh shimmer, không có tiến độ thật, không có lối thoát khi treo; trong khung 3D là quả cầu lưới vàng (wireframe) + vòng quay; Hộ chiếu / popup điểm đến / `/scan` / callback Facebook quay `Loader2`/`.spinner`; `LoadingSpinner.tsx` không còn ai dùng.
- Đã làm: `site/HatMark.tsx` — nét nón quai thao + bóng Nàng Tấm tự vẽ (`stroke-dashoffset`, `.vt-draw` trong globals.css, tắt khi reduced-motion) thay mọi vòng quay toàn khối; `BrandLoader` dùng HatMark + câu văn hoá đổi mỗi 4 s (5 câu, song ngữ) + prop `progress` (hiện %) + quá 20 s ⇒ "Tải lâu hơn bình thường" + nút Thử lại; `AvatarRenderer` bỏ quả cầu lưới, hiện nét vẽ + **% tải thật từ drei `useProgress`** ở phần trên khung (không bị khung chat che), quá 20 s ⇒ Thử lại (dựng lại Canvas); overlay "Đang gọi {búp bê}…" của `AvatarStage` gộp vào đó; skeleton cho Hộ chiếu (hình cuốn sổ) và popup điểm đến; xoá `LoadingSpinner.tsx` + class `.spinner`. Spinner nhỏ TRONG nút (đang gửi…) giữ nguyên — đúng chỗ.
- Kiểm chứng: jest 382/382 (thêm `BrandLoader.test.tsx`); ảnh 1280 VI / 375 EN (model bị giữ chậm 25 s để thấy % và nút Thử lại).

### 4/4 Màn khoá — `style(lock): V3-15 …`
- Lệch trước khi sửa: hộp hết lượt nền trắng đặc + `bg-black/40`, tiêu đề chung "Hết lượt hỏi hôm nay" cho mọi mode, quảng cáo Premium có emoji 💎 + giá, nút cam; khách không có lớp khoá nào ngoài placeholder; `Canvas` còn cổng "chưa có búp bê" với icon `Bot` (V3-08 #12 đã yêu cầu bỏ nhưng mới bỏ một nửa ⇒ tài khoản thường KHÔNG dùng được 5 câu thử).
- Đã làm: `QuotaExhaustedModal` — nền kính mờ (`bg-white/75 backdrop-blur-xl`), ổ khoá lucide nét 1.25, giọng ấm (không đỏ); tài khoản thường hết 5 câu ⇒ **"Quét mã QR trên thẻ câu chuyện để trò chuyện tiếp"** + `UnlockGuide compact` (bấm "Quét mã ngay" ⇒ đóng lớp khoá, mở máy quét); Premium/chủ búp bê hết 50 câu ⇒ "Hết lượt hỏi hôm nay" + giờ lượt mới; Escape đóng, `aria-modal`, portal ra `body` (khung Trợ lý có transform làm lệch `fixed`). Khách ⇒ dòng kính **"Đăng nhập để trò chuyện"** + nút Đăng nhập (giữ 3 câu demo, không chặn). Bỏ cổng "chưa có búp bê" + icon `Bot` trong `Canvas` ⇒ quota quyết định (đúng V3-08 #12 + quyết định freemium). `?scan=1` giờ mở máy quét cả khi đang ở Trợ lý (theo dõi query).
- Lệch có chủ đích so với plan: plan ghi "trò chuyện **không giới hạn**", nhưng quyết định freemium 2026-10-07 là búp bê mở **50 câu/ngày** ⇒ chữ nói đúng thực tế ("mở 50 câu mỗi ngày").
- Kiểm chứng: jest 384/384 (thêm 2 test modal); `e2e/chat-lock.spec.ts` (mới, 2) + `chat-guest.spec.ts` PASS; ảnh member 1280 VI / 375 EN, khách 375 VI / 1280 EN.
- Phát hiện: V3-024 (chip gợi ý chồng chip demo — có từ trước).
- **Chủ dự án kiểm**: bỏ cổng "chưa có búp bê" nghĩa là tài khoản mới (đã xác minh email) chat được 5 câu/ngày trước khi có búp bê — đúng plan V3-08; nếu muốn giữ cổng cũ thì báo.

- **Việc chủ dự án**: DB production đã có phụ đề cũ (seeder không ghi đè) ⇒ vào admin Sản phẩm sửa phụ đề Nàng Tấm bỏ chữ "AI".

## TASK-V3-14 — Animation hướng dẫn mở khoá búp bê — ✅
- Ngày: 2026-10-09
- Commit: `feat(dolls): V3-14 animation hướng dẫn mở khoá búp bê`
- File: TẠO `components/dolls/UnlockGuide.tsx`, `unlockGuideScenes.tsx`, `__tests__/UnlockGuide.test.tsx` (3 test); SỬA `DollDetail.tsx` (sau "Trong hộp"), `DollList.tsx` (dưới búp bê nổi bật), locales (`unlockGuide`).
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | jest | 379/379 PASS |
  | verify.ps1 | PASS |
  | Ảnh chụp 1280 px (đang chạy, cảnh 2) + 360 px giảm chuyển động (4 hình tĩnh lưới 2×2) | đã xem, đúng |
- Lệch / quyết định:
  - GSAP import thẳng `gsap` (không qua `journey/motion` — module đó đăng ký ScrollTrigger, gãy test jsdom); 1 timeline lặp 8 s, bấm bước ⇒ `seek` tới cuối cảnh và dừng, hiện nút "Phát lại".
  - "Quét mã ngay" = link `/{lang}?scan=1` (Canvas mở `QRScanner`); chưa đăng nhập ⇒ `/{lang}/login?returnTo=…` giữ ý định.
  - Bản `compact` đã có prop, gắn vào màn khoá chat ở V3-15.
  - Chưa đo DevTools Performance; animation chỉ đổi `transform`/`opacity` của phần tử SVG.
- STYLE-CHECKLIST: nét 1.5 px theo token, không gradient/emoji ✔ · lucide 1.75 ✔ · chữ bước là text thật + `role=img` aria-label ✔ · vùng bấm ≥ 44 px ✔ · focus ring ✔ · giảm chuyển động ⇒ hình tĩnh ✔ · chỉ chạy khi trong khung nhìn + tab hiện ✔.

## TASK-V3-13 — Hộ chiếu số dạng cuốn sổ, dấu son, tem thị thực — ✅
- Ngày: 2026-10-09
- Commit: `feat(passport): V3-13 Hộ chiếu số dạng cuốn sổ, dấu son, tem thị thực`
- File: TẠO `components/passport/` (`PassportBook.tsx`, `PassportPage.tsx`, `StampGrid.tsx`, `VisaStamps.tsx`, `achievements.ts` + test 4, `usePageFlip.ts`), `e2e/passport-book.spec.ts`; VIẾT LẠI `PassportView.tsx`, `CheckinResultModal.tsx` (bỏ emoji, dấu son rơi); SỬA `Canvas.tsx` (bỏ màn chặn khách — khách thấy bìa + trang mẫu), `ui/HeritageStamp.tsx` (prop `rotation`), `destinations/tabs/LocationTab.tsx` (phát sự kiện `vitale:checkin`), `lib/api.ts`, `globals.css` (`stamp-drop`, `visa-perf`), locales (`passportBook`, bỏ emoji ở `checkin.levelUp`); XOÁ `AchievementsView.tsx`, `RegionPanel.tsx`, `passport/PassportMap.tsx`, `e2e/passport-map.spec.ts`. BE: `gamification/status` thêm `memberSince`, `firstChatAt` (+ `GamificationStatusTests`).
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | `npm run build` | PASS |
  | `npx playwright test e2e/passport-book.spec.ts e2e/destinations-map.spec.ts --project=chromium` | 6/6 PASS (lần đầu dính lỗi dev server V3-020, chạy lại PASS) |
  | `dotnet test --filter GamificationStatusTests` | PASS |
  | grep emoji trong `passport/`, `PassportView`, `CheckinResultModal` | rỗng |
  | verify.ps1 | PASS |
- Lệch / quyết định:
  - Ô tỉnh dựa vào điểm đến **đã công khai** (`/destinations/provinces` + `pins`) và dấu của user; điểm seed cũ chưa công khai không tính.
  - Desktop 3 trang đôi (Bìa|Thông tin · Bắc|Trung · Nam|Thị thực); mobile 6 trang. Kéo tay chỉ cho cảm ứng (chuột dùng nút/phím).
  - Bảng tỉnh → miền nằm trong `achievements.ts` (Bắc 15 · Trung 11 · Nam 8), test kiểm khớp đủ 34 mã `vnMap34.json`.
  - Bỏ hẳn tab XP/cấp độ cũ (cấp độ vẫn hiện trong `CheckinResultModal`). Tem cũ theo cấp/emoji thay bằng 8 tem thị thực của task.
  - Avatar dùng ảnh DiceBear sẵn có của `AuthContext`.
- STYLE-CHECKLIST: không gradient/glow/emoji ✔ · lucide nét 1.5–1.75 ✔ · không chữ "AI" ✔ · bóng 1 hướng ✔ · Fraunces/Nunito ✔ · vùng bấm ≥ 44 px (e2e kiểm ở 360 px) ✔ · focus ring + trả focus về ô tỉnh khi đóng popup ✔ · animation transform/opacity + giảm chuyển động ✔ · 360/1280 × EN/VI (e2e), không tràn ngang ✔.
- Việc chủ dự án: deploy BE (không có migration) + FE.

## TASK-V3-12 — Bản đồ điểm đến 34 tỉnh tràn viền, popup Ảnh / GPS / Câu chuyện — ✅
- Ngày: 2026-10-09
- Commit: `feat(discover): V3-12 bản đồ điểm đến 34 tỉnh tràn viền, vẽ nét, popup ảnh/GPS/câu chuyện`
- File: TẠO `components/destinations/` (`DestinationMap.tsx`, `DestinationPopup.tsx`, `tabs/PhotosTab.tsx`, `tabs/LocationTab.tsx`, `tabs/StoryTab.tsx`, `useViewBoxZoom.ts`, `placeLabelLayout.ts` + test 7), `e2e/destinations-map.spec.ts`; VIẾT LẠI `journey/VietnamInkMap.tsx` (chỉ tiêu đề + bản đồ tải động); SỬA `locales/en.ts`, `vi.ts` (bỏ `journey.map.places`/miền, thêm chuỗi popup), `lib/destinationsApi.ts` (`pins`), `lib/geolocation.ts` (chuyển `checkinVerdict` từ admin sang, admin re-export), `noHardcodedText.test.ts`; XOÁ `journey/vnMapData.ts`, `journey/placeLabels.ts`, test cũ. BE: `ProvinceSummary` thêm `Pins` (+ assert trong `DestinationsTests`).
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | `npm run build` | PASS |
  | verify.ps1 | PASS — build 0 lỗi; BE pass hết; tsc 0; jest 372/372 |
  | `npx playwright test e2e/destinations-map.spec.ts e2e/passport-map.spec.ts --project=chromium` | 4/4 PASS (lần đầu dính lỗi dev server V3-020, chạy lại PASS) |
  | Ảnh chụp 360 / 768 / 1440 × EN/VI với 64 điểm thật | đã xem: không nhãn đè, nhãn chủ quyền luôn hiện; sau khi xem đã sửa: nhãn tránh vùng nhãn Hoàng Sa/Trường Sa/Biển Đông, ước lượng bề rộng chữ rộng hơn, viền tỉnh đậm hơn |
- Lệch / quyết định:
  - Không có 1 đường viền cả nước trong `vnMap34.json` ⇒ "vẽ viền" = vẽ nét 34 tỉnh so le 25 ms Bắc → Nam (mỗi tỉnh 1,2 s), đảo + nhãn 1,9 s, ghim 2,3 s (tổng < 3 s). Bấm được ngay khi đang vẽ; giảm chuyển động ⇒ hiện ngay.
  - Bỏ lớp trang trí núi/sóng/sông cũ (toạ độ hệ 620×900 cũ, không khớp bản đồ mới).
  - Nhãn "Biển Đông" đặt ở (880, 540) thay `seaLabel` của JSON (nằm sát bờ Quy Nhơn, bị nhãn điểm đến đè).
  - API `/destinations/provinces` thêm `pins` để vẽ ghim toàn quốc mà không phải tải 33 tỉnh.
  - Popup desktop: panel bên phải trong khung bản đồ; mobile: bottom sheet `fixed`, kéo tay cầm quá 30% ⇒ đóng. Zoom chừa phần bị popup che (`fitViewBox` reserveRight 0.42 / reserveBottom 0.55).
  - Check-in dùng API có sẵn với `checkpointId`; nút chỉ hiện khi trong bán kính theo đúng công thức server.
  - Chưa đo Performance (CPU 4× chậm ≥ 50 fps) — zoom ghi thẳng `viewBox` bằng rAF, không render React mỗi khung.
- STYLE-CHECKLIST: không gradient/glow/emoji ✔ · icon lucide 1.75 ✔ · không chữ "AI" ✔ · ảnh thật (Commons) ✔ · bóng mềm 1 hướng ✔ · Fraunces/Nunito + Dancing Script cho dòng tóm tắt ✔ · vùng bấm ≥ 44 px (ghim, nút popup) ✔ · focus ring ✔ · animation transform/opacity + nhánh giảm chuyển động ✔ · 360/768/1440 × EN/VI ✔ · kính mờ có nền dự phòng khi không hỗ trợ `backdrop-filter` ✔.
- Việc chủ dự án: deploy BE + FE; sau khi nhập + công khai điểm đến (V3-18) mở `/vi/discover` mục 09 để xem.

## TASK-V3-11 (đợt 2) — 59 điểm đến còn lại, 33/34 tỉnh — ✅ chờ chủ dự án đọc lại 1 lần
- Ngày: 2026-10-09
- Commit: `content(destinations): V3-11 cả nước — 59 điểm đến EN/VI`
- Chủ dự án dặn "hoàn thiện hết, check lại 1 thể" ⇒ không dừng duyệt từng miền (khác mục 6 của task).
- Cách làm: 7 agent song song theo vùng, cùng 1 bản hướng dẫn (giọng theo 5 bài mẫu đã duyệt, chỉ nguồn đã đọc, chỉ ảnh Commons CC0/PD/CC BY/CC BY-SA ngang ≥ 1600 px, chi tiết mâu thuẫn ⇒ bỏ); mỗi agent chỉ ghi vào thư mục tỉnh của mình, không chạy git.
- Kết quả: **64 điểm** (5 mẫu + 59), **184 ảnh**, 33/34 tỉnh. Tỉnh trống: **LC (Lai Châu)** — nguồn duy nhất tự mâu thuẫn, để trống theo mục 1 của task.
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | `node scripts/lint-destinations.mjs` | PASS — 64 điểm, 184 ảnh |
  | verify.ps1 | PASS |
- Bỏ ngoài: **Côn Đảo** (cách tâm TP.HCM 261 km > 250 km của lint — nếu muốn có, nới luật lint cho đảo), Bạc Liêu (thiếu ảnh/nguồn), cù lao An Bình (nguồn mỏng ⇒ thay Cồn Phụng), Tháp Bánh Ít (⇒ Tháp Đôi).
- Việc chủ dự án: đọc nhanh các bài + xem ảnh qua `content/destinations/CREDITS.md`; mở bản đồ kiểm các tọa độ ghi bên dưới (sửa được trong admin: dán link Google Maps vào ô tọa độ); nhập JSON trong admin rồi công khai từng điểm.

### Báo cáo theo vùng (chi tiết bỏ vì nguồn mâu thuẫn, tọa độ nên kiểm)
#### Miền Trung (HUE, DN, QNG, GL) — 8 điểm
- File: HUE/lang-tu-duc, HUE/chua-thien-mu, DN/thanh-dia-my-son, DN/ngu-hanh-son, QNG/dao-ly-son, QNG/nha-tho-go-kon-tum, GL/bien-ho-pleiku (vast nhưng 1500 m — hồ rộng ~1,5 km), GL/thap-doi-quy-nhon.
- Đổi: Tháp Bánh Ít ⇒ Tháp Đôi (Bánh Ít thiếu nguồn).
- Bỏ chi tiết mâu thuẫn: năm xong lăng Tự Đức, số vợ; chuông Thiên Mụ (ghi "hơn hai tấn"); khoảng cách/năm phá tháp Mỹ Sơn; độ cao Thủy Sơn; tuổi núi lửa Lý Sơn; tượng Quan Âm Biển Hồ; "tháp thứ ba" Tháp Đôi.
- Tọa độ nên kiểm: Lăng Tự Đức (cổng vé), Lý Sơn (tâm đảo, không phải cảng), Biển Hồ (bờ nam), Ngũ Hành Sơn (chân 156 bậc?), Mỹ Sơn (cụm B-C-D, cách cổng ~1 km).
- Ảnh nên xem bằng mắt: Lý Sơn (minhphuc_99kdd), Ngũ Hành Sơn (Kuroczynski).

#### TP.HCM + Đồng Tháp — 5 điểm
- HCM/dinh-doc-lap, HCM/cho-ben-thanh, HCM/dia-dao-cu-chi (Bến Đình), DT/vuon-quoc-gia-tram-chim, DT/khu-di-tich-go-thap.
- Bỏ Côn Đảo: cách tâm HCM 261 km > 250 (luật lint) — cần ngoại lệ đảo.
- Bỏ chi tiết: giờ xe tăng vào Dinh, loại xe tăng; giờ chợ đêm; độ sâu địa đạo (ghi ~200 km năm 1965); không hứa thấy sếu (2024 chỉ 4 con).
- Tọa độ nên kiểm: Tràm Chim (geotag chòi canh, chưa rõ bến xuồng), Gò Tháp (cổng cách 1,4 km), Dinh Độc Lập (bãi cỏ trước, cổng 135 NKKN cách 150–200 m — sát mép bán kính 150).

#### Núi phía Bắc — 9 điểm
- TQ/cao-nguyen-da-dong-van, TQ/khu-di-tich-tan-trao, CB/thac-ban-gioc, CB/khu-di-tich-pac-bo, LCAI/ruong-bac-thang-mu-cang-chai, TN/ho-ba-be, DB/di-tich-chien-truong-dien-bien-phu, LS/dong-tam-thanh, SL/cao-nguyen-moc-chau.
- Bỏ LC (Lai Châu): chỉ có bài vi "Đèo Ô Quy Hồ" tự mâu thuẫn ⇒ tỉnh để trống.
- Bỏ chi tiết mâu thuẫn: diện tích/số dân tộc Đồng Văn; độ cao thác Bản Giốc; ngày Bác về Pác Bó (ghi "đầu năm 1941"); tuổi/diện tích hồ Ba Bể; niên đại tượng Tam Thanh; mùa hoa Mộc Châu.
- Tọa độ nên kiểm: Tân Trào (tâm xã, vast 3000 — nên đổi về đình Tân Trào, complex 400), Mộc Châu, Ba Bể (bến thuyền?), Tam Thanh (lệch 300 m giữa 2 nguồn), Pác Bó (hang sát mép 400 m), Mù Cang Chải (La Pán Tẩn).

#### Tây Nguyên / Nam Trung Bộ / Đông Nam Bộ — 9 điểm
- DL/ho-lak, DL/ganh-da-dia (bán kính 300), KH/thap-ba-po-nagar, KH/thap-po-klong-garai, LD/ho-xuan-huong (1000), LD/doi-cat-mui-ne (600), DNI/vuon-quoc-gia-cat-tien, TNI/nui-ba-den, TNI/toa-thanh-tay-ninh.
- Hồ Lắk thay Buôn Đôn (không nhắc cưỡi voi). Mũi Né tư liệu mỏng.
- Bỏ chi tiết: diện tích hồ Lắk; số cột Gành Đá Đĩa; chiều cao tháp/tượng Po Nagar; năm gộp Cát Tiên; độ cao Bà Đen ("gần 1.000 m"); giờ cúng Tòa Thánh; "18 màu cát" Mũi Né.
- Lưu ý: Đồng Nai trên Wikipedia là "Thành phố Đồng Nai" — vnMap34 ghi "Đồng Nai"; lối leo bộ Bà Đen tạm dừng từ 2021.
- Tọa độ nên kiểm: hồ Lắk (tâm hồ), Gành Đá Đĩa, Mũi Né (kém chắc nhất — Đồi Hồng), Cát Tiên (trụ sở), Bà Đen (ga cáp treo), hồ Xuân Hương (nên dời về Thủy Tạ), Po Klong Garai (lệch 200 m).

#### Đồng bằng sông Hồng + Phú Thọ — 11 điểm
- PT/den-hung, PT/tam-dao, PT/mai-chau, BN/chua-but-thap, BN/chua-dau, HN/ho-hoan-kiem, HN/hoang-thanh-thang-long, HP/dao-cat-ba, HP/con-son-kiep-bac, HY/pho-hien, QN/yen-tu.
- Yếu: Mai Châu (nguồn mỏng), Côn Sơn–Kiếp Bạc (2 ảnh đều Kiếp Bạc, 1 ảnh đen trắng 1904; check-in ở cổng đền Kiếp Bạc), chùa Dâu (2 ảnh).
- Bỏ chi tiết: "Bản Lác hơn 700 năm"; năm tháp Hòa Phong; niên đại chùa Dâu ("tương truyền thế kỷ đầu CN"); năm cầu Thê Húc; khoảng cách HN–Tam Đảo; lễ hội Yên Tử.
- Tọa độ nên kiểm (ưu tiên): Yên Tử (chùa Lân? hay Giải Oan/cáp treo), Côn Sơn–Kiếp Bạc, Đền Hùng (cổng chính), Mai Châu, Tam Đảo, Hoàng thành (cổng vé đường Hoàng Diệu), Cát Bà.
- Ảnh nên xem: đám đông lễ hội Đền Hùng, Yên Tử.

#### ĐBSCL — 8 điểm
- AG/mieu-ba-chua-xu-nui-sam, AG/rung-tram-tra-su, AG/phu-quoc (check-in Dinh Cậu), VL/ao-ba-om (gộp chùa Âng), VL/con-phung (800 m), CT/cho-noi-cai-rang, CT/chua-doi, CM/mui-ca-mau (600 m).
- Bỏ: Bạc Liêu (không đủ ảnh/nguồn), cù lao An Bình (nguồn mỏng ⇒ thay Cồn Phụng).
- Bỏ chi tiết: tượng Bà Chúa Xứ (Vishnu/Shiva ⇒ "một vị nam thần"); năm chùa Dơi; độ dài cầu tre Trà Sư; mùa mưa Phú Quốc (chỉ ghi 12–3 khô); năm lập Đạo Dừa; diện tích Ao Bà Om.
- Tọa độ nên kiểm: Mũi Cà Mau (lệch ~2 km giữa OSM và vi.wiki), Cồn Phụng (tâm cồn), chợ nổi Cái Răng (trên sông), Trà Sư (quầy vé), Ao Bà Om.

#### Ninh Bình – Quảng Trị — 9 điểm
- NB/trang-an, NB/co-do-hoa-lu, TH/thanh-nha-ho, TH/pu-luong, NA/lang-sen-kim-lien, HT/nga-ba-dong-loc (1500 m — tọa độ là tâm xã), QT/phong-nha-ke-bang, QT/dia-dao-vinh-moc, QT/thanh-co-quang-tri.
- Bỏ chi tiết: trọng lượng đá thành nhà Hồ; năm xây gạch thành cổ QT (ghi 81 ngày đêm theo VI); năm Bác ở Kim Liên; giờ bom Đồng Lộc; độ sâu/năm Vịnh Mốc; chiều dài động Phong Nha; số loài Pù Luông.
- Tọa độ nên kiểm (ưu tiên): Ngã ba Đồng Lộc (tâm xã — sửa về khu di tích rồi trả 400 m), Pù Luông (tâm xã), Thành nhà Hồ (cổng Nam ước tính), Phong Nha (bến thuyền sông Son; động cách 3,5 km), Tràng An (bến thuyền), Hoa Lư, Kim Liên (lệch nhẹ giữa 2 nguồn).
- Ảnh nên xem: cổng Đồng Lộc (có khách ở xa).

## TASK-V3-11 — Nội dung điểm đến EN/VI — 5 điểm mẫu — ✅ (đã duyệt 2026-10-08)
- Ngày: 2026-10-07
- Commit: xem `git log --grep "V3-11"`
- File: tạo `content/destinations/{HN,QN,HUE,DN,LCAI}/*.json` (Văn Miếu, Vịnh Hạ Long, Đại Nội Huế, Phố cổ Hội An, Sa Pa), `content/destinations/CREDITS.md` (sinh tự động), `scripts/lint-destinations.mjs`; `.gitignore` thêm `content/destinations/_images/`.
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | `node scripts/lint-destinations.mjs` | PASS — 5 điểm, 14 ảnh (đủ trường, độ dài, nguồn, giấy phép, toạ độ ≤ 250 km tâm tỉnh, không từ cấm/emoji); thử bán kính 9000 ⇒ FAIL đúng |
  | verify.ps1 | PASS |
- Cách làm / quyết định:
  - Mọi năm, con số, truyền thuyết lấy từ nguồn ghi trong `sources` (Wikipedia EN/VI, văn bản sáp nhập 2025). UNESCO chặn tải trang tự động nên chưa dẫn trực tiếp. Chi tiết nguồn mâu thuẫn ⇒ bỏ (năm xây nhà thờ đá Sa Pa: 1925 hay 1934; độ cao Fansipan).
  - Toạ độ: theo toạ độ Wikipedia và trung vị geotag ảnh Commons (Nominatim/OSM chặn truy vấn tự động) — chủ dự án nên mở bản đồ kiểm 5 điểm.
  - Ảnh: chỉ Wikimedia Commons, CC0 / CC BY / CC BY-SA, ngang, ≥ 1600 px; chưa xem bằng mắt từng ảnh để loại mặt người rõ.
  - Script nhập (idempotent theo `slug`, `is_published=false`, tải ảnh Commons lên R2) **làm sau khi chủ dự án duyệt giọng văn** — tránh làm lại nếu mẫu JSON đổi.
- Việc chủ dự án: ~~duyệt giọng văn~~ đã duyệt 2026-10-08. Script nhập làm ở V3-18 (`POST /admin/checkpoints/import`, nút "Nhập JSON").

## TASK-V3-08.1 — Hợp nhất freemium của Dương (origin/main) với giới hạn chat V3-08 — ✅
- Ngày: 2026-10-07
- Commit: merge commit "merge: hợp nhất freemium (Dương) với giới hạn chat V3-08"
- Thiết kế (chủ dự án chốt): khách chỉ xem 3 câu demo; tài khoản thường 5 lượt / 24 h từ câu đầu; Premium hoặc đã quét QR 50 lượt; lượt quy ra token (`CHAT_TOKENS_PER_QUESTION`); bắt buộc xác minh email; ≤ 3 tài khoản thường / IP / 24 h; MiniMax là mô hình chính.
- File chính: BE `ChatQuotaService` (một nguồn sự thật, dùng bảng `chat_quota_usage` của Dương + cột `tokens_used`), `ChatQuotaUsageRepository` (giữ chỗ nguyên tử, IP), `ChatDailyUsageRepository` (chỉ ngân sách hệ thống), `QuotaService`/`QuotaController` (Dương — đọc từ `IChatQuotaService`, lời chào chỉ gọi LLM khi hết lượt + chặn 10 phút), `ChatController` (IP hash, hoàn lượt khi AI lỗi, segmenter tuỳ chọn + sự kiện `corrected_content`), `Admin/UsersController` (+`POST …/premium`), `ChatProviderChainBuilder` (MiniMax trước), `ChatIpAccount` + migration `ChatQuotaTokensAndIpLimit`; xoá `AdminController` cũ, `QuotaExceededException`. FE `ChatContext` (mode `premium`, đọc `errorCode` khi stream lỗi, `requestGreeting`), `GuestLockOverlay` ⇒ `QuotaExhaustedModal` (Dương), `GuestQuotaBanner` + `QuotaIndicator` (Dương), `lib/api/quota.ts` (dùng `API_BASE_URL`), câu lỗi i18n. `.env.example`, `docker-compose.yml`.
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | verify.ps1 | PASS — build 0 lỗi; BE 528/528; tsc 0; jest 358/358 |
  | `ChatLimitsTests` (11) | khách 401, 5 lượt rồi 403, trả lời dài tốn nhiều lượt, 10 request song song ⇒ đúng 5, hoàn lượt khi AI lỗi, email chưa xác minh 403, búp bê ⇒ premium 50, gói Premium, IP thứ 4 ⇒ 429, ngân sách hệ thống 503 |
  | migrate.ps1 (DB dev) | áp `AddChatQuotaAndSubscription` + `ChatQuotaTokensAndIpLimit` OK |
- Lệch / quyết định:
  - Code của Dương bị mất khi merge trước đó (mapping DbContext, DI) ⇒ đã khôi phục; test của Dương dùng collection `"postgres"` không tồn tại + vi phạm FK ⇒ sửa sang `[Collection("api")]`.
  - Migration sinh tự động lặp lại bảng của Dương (snapshot cũ thiếu) ⇒ bỏ phần trùng bằng tay, `has-pending-model-changes` sạch.
  - Không port cơ chế "thử lại khi dính chữ" của segmenter (tốn thêm 1 lần gọi AI / câu).
  - Nút "Nâng cấp Premium" ⇒ trang Liên hệ (chưa có thanh toán).
- Việc chủ dự án: deploy BE (migration 2 file) + FE; đặt biến `CHAT_*` theo `.env.example`; cân nhắc `CHAT_GLOBAL_DAILY_TOKENS` = 400000 ≈ 80 câu/ngày toàn hệ thống nếu 1 câu ≈ 5000 token — nên nâng; đo token thật / câu để chỉnh `CHAT_TOKENS_PER_QUESTION`.

## TASK-V3-10 — Backend điểm đến: câu chuyện, ảnh, loại, bán kính tới 5 km — ✅
- Ngày: 2026-10-07
- Commit: xem `git log --grep "V3-10"`
- File: BE tạo `Domain/Enums/PlaceType.cs`, `Domain/Entities/CheckpointImage.cs`, `Domain/Exceptions/AppErrors.cs`, `Application/DTOs/Destinations/DestinationDtos.cs`, `IDestinationService.cs`, `Infrastructure/Services/DestinationService.cs`, `WebApi/Controllers/DestinationsController.cs`, migration `CheckpointDestinationContent`, test `Domain.Tests/Entities/CheckpointTests.cs` (14), `WebApi.IntegrationTests/DestinationsTests.cs` (6); sửa `Checkpoint.cs`, `ApplicationDbContext.cs`, `CreateCheckpointRequest.cs`, `PatchCheckpointRequest.cs` (+ DTO ảnh/sắp xếp), `ContentController.cs` (trường mới, reorder, ảnh upload-url/xác minh/xoá/reorder), `ICheckpointRepository`/`CheckpointRepository` (`GetPublishedWithDetailsAsync`), 3 repo giả trong test, `Program.cs` (DI). FE tạo `src/lib/destinationsApi.ts`, `src/lib/adminCheckpoints.ts`; sửa `app/admin/checkpoints/page.tsx` (chỉ giới hạn bán kính 50–5000, mặc định 150). Docs: `01-CONTRACTS.md` thêm 6 mã lỗi.
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | `dotnet ef migrations has-pending-model-changes` | No changes |
  | verify.ps1 | PASS — build 0 lỗi; BE 435/435; tsc 0; jest 352/352 |
  | migrate.ps1 (DB dev) | áp `CheckpointDestinationContent` OK; 32 điểm ⇒ `place_type='spot'` |
  | `curl …/destinations/provinces?lang=vi` | **không chạy** — WebApi chạy tay thiếu biến môi trường (không đọc `.env`); hình dạng JSON được `DestinationsTests` kiểm trên Postgres thật |
- Số dòng bị migration đổi: DB dev 0 điểm có bán kính < 50 hoặc > 5000, 0 điểm lệch toạ độ. Prod chưa biết — migration tự nâng lên 50 / hạ xuống 5000; CHECK toạ độ đặt `NOT VALID` để không chặn deploy nếu prod có dòng lệch.
- Lệch so với task + lý do:
  - Kích thước ảnh (width/height) do client gửi (đọc từ `<canvas>` khi resize), server chỉ xác minh object tồn tại, ≤ 8 MB và chữ ký JPEG/PNG/WebP — đọc kích thước JPEG phía server cần quét SOF, không đáng thêm code/thư viện.
  - `lang` thiếu/khác `vi` ⇒ `en` (mặc định của site).
  - Thêm `PATCH …/images/reorder` + `DELETE …/images/{id}` theo `01-CONTRACTS.md` (task chỉ nêu reorder điểm). Xoá ảnh cuối ⇒ tự gỡ công khai.
  - Sửa giới hạn bán kính trên trang admin hiện có (10–1000 ⇒ 50–5000) để form cũ không gửi giá trị bị backend từ chối; UI nội dung đầy đủ để V3-18.
- FINDINGS: V3-010 ✅.
- Việc chủ dự án: deploy backend với `RUN_MIGRATIONS_ON_STARTUP=true` 1 lần (migration `CheckpointDestinationContent`); trước đó nên chạy trên Neon: `select count(*) from checkpoints where radius < 50 or radius > 5000;` để biết số điểm bị đổi bán kính.
- Effort task kế: V3-11 = H.

## TASK-V3-09 — Rà ẩn danh/khách cũ — ✅
- Ngày: 2026-10-07
- Commit: `git log --grep "V3-09 rà soát"`
- File: tạo `docs/v3/V3-09-ANONYMOUS-AUDIT.md`, `frontend/e2e/anonymous.spec.ts`; sửa `frontend/src/components/Canvas.tsx` (`onLogout` xoá `vitale_chat_sessions_v1`, `vitale:pendingClaim`, `vitale:serverQuota`, `vitale:pendingChat`, `vitale_jwt`).
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | verify.ps1 | PASS — build 0 lỗi; BE 422/422; tsc 0; jest 352/352 |
  | `npx playwright test e2e/anonymous.spec.ts` | 5/5 PASS |
- Phát hiện chính (`V3-09-ANONYMOUS-AUDIT.md`):
  - Bảng `guest_chat_usages` + entity `GuestChatUsage` + nhánh IP của `ChatQuotaService` + `HashClientIp()` trong `ChatController` ⇒ **code chết** sau V3-08 (không còn ghi, không còn đọc). Đề xuất gỡ ở V3-09.1 — chờ chủ dự án duyệt.
  - `[AllowAnonymous]`: 6 endpoint (staff login/refresh/logout, gamification nearby, health, chat quota) đều hợp lý.
  - `vitale_chat_sessions_v1` (lịch sử chat) còn localStorage sau logout ⇒ dữ liệu cá nhân lộ trên máy dùng chung. ĐÃ sửa.
  - `vitale:pendingClaim` còn localStorage sau logout. ĐÃ sửa.
  - `vitale_jwt` (TASK-07) vẫn còn dù đã bỏ cách lưu ở JWT mới; vẫn xoá phòng ngừa.
- Câu hỏi mở: có cần ghi lại số lần chat trước đây theo IP không? Nếu không ⇒ xoá bảng ở V3-09.1.
- Việc chủ dự án: trả lời QUESTIONS; mở `docs/v3/V3-09-ANONYMOUS-AUDIT.md` để biết chi tiết.
- Effort task kế: V3-10 = L.

## TASK-V3-08 — Chat E3 (commit 2/2 FE) — ✅
- Ngày: 2026-10-07
- Commit: `git log --grep "V3-08 3 câu demo"`
- File: tạo `src/lib/pendingChat.ts` (+test 4), `src/content/demoChat.ts` (3 câu EN/VI + 3 câu trả lời), `src/components/Chat/GuestDemo.tsx`, `e2e/chat-guest.spec.ts`; sửa `context/ChatContext.tsx` (quota type mới `{mode, limit, remaining, resetAt}` + sessionStorage; `sendMessage(text, prefillAnswer?)` cho demo; `animateAssistantText` theo rAF, `prefers-reduced-motion` ⇒ hiện ngay; lưu `pendingChat` khi 401; tự gửi lại khi quota vừa chuyển sang `owner`/`member_trial`; `reportClientError` thay `console.warn`), `components/Chat/CompanionInput.tsx` (khách gõ ⇒ lưu + sang /login?returnTo=…; placeholder khoá; icon ổ khoá), `GuestQuotaBanner.tsx` (đổi sang `mode === 'member_trial'`), `GuestLockOverlay.tsx` (giữ `quota.locked`), `CompanionPanel.tsx` (đặt `GuestDemo` ngay trên input), `Canvas.tsx` (bỏ chặn khách; cổng "chưa có búp bê" chỉ hiện cho user đã đăng ký), `locales/en.ts`+`vi.ts` (`inputPlaceholderLocked`, `demoTitle`).
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | verify.ps1 | PASS — build 0 lỗi; BE 422/422; tsc 0; jest 352/352 |
  | `npx playwright test e2e/chat-guest.spec.ts e2e/routing.spec.ts` | 13/13 PASS ổn định (chạy lại 2 lần) |
- Lệch so với task:
  - `MessageBubble` không sửa — markdown render đã OK.
  - `MessageBubble` không cần dùng `prefers-reduced-motion` riêng vì `animateAssistantText` đã chuyển sang hiện ngay khi reduce.
  - `quota: null` ban đầu được hydrate từ `sessionStorage` (nếu có) để tránh nháy banner.
- Lưu ý: backend chat 401 tới từ việc cố ý — chỉ chuyển sang login khi nhận `CHAT_LOGIN_REQUIRED` từ `/chat/stream`. Khác với E1 (mở Trợ lý cho khách — đã làm từ V3-08 backend: `quota.mode === 'guest_demo'` cho phép 3 chip demo).
- Việc chủ dự án: deploy FE + BE. Probe 15 câu prompt injection thật với MiniMax (V3-19/V3-21).
- Effort task kế: V3-09 = S.

## TASK-V3-07 — Header + đổi tên Hộ chiếu số — ✅
- Ngày: 2026-10-07
- Commit: `git log --grep "V3-07"`
- File: tạo `src/hooks/useNavOverflow.ts`, `src/components/site/__tests__/SiteHeader.test.tsx` (3), `e2e/header.spec.ts`; sửa `SiteHeader.tsx`, `AccountMenu.tsx`, `locales/en.ts`, `locales/vi.ts`, `globals.css` (`scroll-padding-top`), `Canvas.tsx` + `DollList.tsx` (comment); xoá `src/dictionaries/` (bản từ điển cũ, không file nào import).
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | `grep -rnE "AI Passport\|Hộ chiếu AI\|AI PASSPORT" frontend/src` | rỗng |
  | verify.ps1 | PASS — build 0 lỗi; BE 389/389; tsc 0; jest 348/348 |
  | `npx playwright test e2e/header.spec.ts --project=chromium` | 8/8 PASS (320…1920 × EN/VI, ảnh ở `frontend/test-results/header/`) |
- Câu đã viết lại bỏ chữ "AI": subSlogan (EN "a digital passport on your phone" / VI "hộ chiếu số trên điện thoại"), `guideTitle` ("3D guide" / "Hướng dẫn viên 3D"), `guideSignInDesc` ("your guide to…" / "hướng dẫn viên về…"), mọi "AI Passport"/"Hộ chiếu AI" ⇒ "Digital Passport"/"Hộ chiếu số". Nhãn nav: Nàng Tấm · Khám phá · Búp bê · Hộ chiếu số · Liên hệ (EN: Nang Tam · Discover · Dolls · Digital Passport · Contact); Trợ lý bỏ khoá.
- Lệch so với task + lý do (tự quyết):
  - `LanguageSwitch` không sửa — đã có 2 ô cố định `w-9`.
  - Thu gọn: nav luôn được dựng (để đo) và `invisible` + `aria-hidden` + `tabIndex=-1` khi không vừa; trước khi đo dùng fallback `lg`. Không cần độ trễ riêng: khi thu gọn, nút menu chiếm chỗ nên cột giữa hẹp hơn ⇒ không nhấp nháy ở mép.
  - Cụm EN/VI + Đăng nhập hiện từ 768 px (`md`) cùng nút menu; < 768 px chỉ logo + menu.
  - Header không còn co lại khi cuộn (cố định 56/64 px theo mục 6) — vẫn đổ bóng khi cuộn.
  - `scroll-padding-top` đặt ở `globals.css` (file ngoài danh sách, 2 dòng).
- STYLE-CHECKLIST: ✅ không gradient/glow · ✅ icon lucide · ✅ không chữ "AI" phía khách · ➖ ảnh (không đổi) · ✅ điểm nhấn (mục active) · ✅ bóng mềm · ✅ font giữ nguyên · ➖ chữ hướng dẫn · ✅ tương phản (giữ màu cũ) · ✅ vùng bấm ≥ 44 px (`min-h-11`) · ✅ animation transform/opacity (giữ cũ) · ✅ 320–1920 × EN/VI không tràn.
- FINDINGS: V3-009 ✅.
- Việc chủ dự án: xem ảnh `frontend/test-results/header/*.png` hoặc mở site sau deploy ở 1024 px tiếng Việt.
- Effort task kế: V3-08 = H.

## TASK-V3-06 — Route và điều hướng — ✅
- Ngày: 2026-10-07
- Commit: `git log --grep "V3-06"`
- File: tạo `src/lib/routes.ts` (+ test 5 ca), `src/app/[lang]/layout.tsx` (+`meta.ts`), `[lang]/page.tsx`, `discover|dolls|passport|contact|login|account/page.tsx`, `components/site/RootRedirect.tsx`, `e2e/routing.spec.ts`; sửa `app/page.tsx`, `CanvasWrapper.tsx`, `Canvas.tsx` (đăng xuất), `SiteHeader.tsx` (`<Link>`), `LanguageContext.tsx`, `PendingClaimRunner.tsx`, `ScanClient.tsx` (chỉ đích chuyển hướng), `AuthScreen.tsx` (`returnTo`), `CompanionTopBar.tsx`, `CompanionControls.tsx` (link chia sẻ), `DollCard.tsx`, `LegalPage.tsx`, 3 trang `auth/*`; 2 test jest + 5 spec e2e cũ đổi `?screen=` sang URL mới; xoá `public/sw.js`.
- Kiểm chứng:
  | Lệnh | Kết quả |
  |---|---|
  | verify.ps1 | PASS — build 0 lỗi/11 cảnh báo; BE 389/389; tsc 0; jest 345/345 |
  | `npm run build` | PASS — `out/en.html`, `out/vi.html`, `out/vi/discover.html`, `out/en/dolls.html`, `out/en/login.html`, `out/en/account.html` |
  | `npx playwright test routing scan-claim i18n passport-map contact-request --project=chromium` | 21/21 PASS (routing+scan-claim chạy lại 3 lần liên tiếp đều PASS) |
  | `grep -rn "screen=" src` | chỉ còn trong `routes.ts` (đọc link cũ) và comment |
- Lệch so với task + lý do (tự quyết):
  - `trailingSlash: false` giữ nguyên ⇒ file là `out/en.html`, `out/en/dolls.html` (không phải `out/en/index.html` như mục 6 ghi); Cloudflare Pages phục vụ `/en` và `/en/dolls` đúng file này. URL không có `/` cuối.
  - Không tạo `public/_redirects` — không cần dòng nào (gốc `/` do `RootRedirect` phía client xử lý để đọc `?screen=` + ngôn ngữ đã lưu).
  - Không sửa `AccountMenu.tsx`, `AuthContext.tsx`, `useDollRoute.ts`: AccountMenu không tự điều hướng; đăng xuất nằm ở `Canvas.onLogout` (gọi `logout()` rồi `location.replace('/{lang}/discover')` — tải lại hẳn để Back không thấy dữ liệu cũ); `useDollRoute` dùng `history.pushState` mà App Router đồng bộ được.
  - Test "model không tải lại": headless không tải `.glb` (0 request) ⇒ test kiểm thêm cửa sổ không tải lại + node `<canvas>` giữ nguyên, và `.glb ≤ 1`.
  - Gõ `/en` trước khi hydrate: `[lang]/layout` bọc `CanvasWrapper` trong `Suspense` (do `useSearchParams`).
- FINDINGS: V3-012 ✅; mới V3-020 (e2e + `.next` dùng chung).
- LESSONS: L-006 (heredoc/sed gộp `\`) — 2 lần.
- Việc chủ dự án: deploy FE; mở `vitale.com.vn/` ⇒ tới `/en`; F5 ở `/en/dolls`; đăng xuất ⇒ `/en/discover`.
- Effort task kế: V3-07 = M.

## TASK-V3-05 — Dọn model 3D — ✅
- Ngày: 2026-10-07
- Commit: `git log --grep "V3-05"`
- Bước 0 (tự quyết): file `public/models/avatar.glb` 6,4 MB (không còn code nào tham chiếu ngoài seeder + chuỗi locale) · `nangtam.glb` 4,0 MB (dùng). DB dev: `characters` 11111111-…-0001 "Nàng Tấm (model 3D cũ)" `/models/avatar.glb` — 0 búp bê, 0 checkpoint trỏ tới; 99999999-…-0005 "Nàng Tấm" `/models/nangtam.glb` — 1 búp bê. Seeder không ghi đè `model_url` của Nàng Tấm (V-004 đã sửa: `ON CONFLICT` chỉ cập nhật name/description).
- File: xoá `frontend/public/models/avatar.glb`; tạo `frontend/src/lib/defaultModel.ts` (hằng số dùng chung `NEXT_PUBLIC_DEFAULT_MODEL_URL` → `NEXT_PUBLIC_AVATAR_MODEL_URL` → `/models/nangtam.glb`), migration `RetireLegacyAvatarCharacter`; sửa `DatabaseSeeder.cs` (bỏ seed nhân vật cũ), `AvatarRenderer.tsx`, `dollsFallback.ts`, `locales/en.ts`, `vi.ts` (`missingModel` chung), `.env.example` (gốc — `frontend/.env.example` bị gitignore).
- Lệch: migration **ẩn (is_deleted=true)** thay vì xoá cứng nhân vật cũ — đảo ngược được, tránh xoá dữ liệu production.
- Kiểm chứng: grep `avatar.glb` (trừ Migrations) ⇒ rỗng; migration áp DB dev OK (nhân vật cũ is_deleted=t); verify.ps1 PASS. Kiểm tay màn 3D (khẩu hình + vẫy tay) **chưa làm** — model không đổi (vẫn `nangtam.glb`).
- Việc chủ dự án: admin → Model 3D → upload `frontend/public/models/nangtam.glb` → gắn búp bê Nàng Tấm → kiểm kích thước + ngày tải; copy URL R2 → đặt `NEXT_PUBLIC_DEFAULT_MODEL_URL` trên Cloudflare Pages → deploy lại.
- Effort task kế: V3-06 = X (2 phiên).

## TASK-V3-04 — Proxy API qua Cloudflare Pages Functions — ✅ (code) / ⏸️ (chuyển đổi production do chủ dự án)
- Ngày: 2026-10-07
- Commit: `git log --grep "V3-04"` (1: proxy + backend; 2: frontend API_BASE tương đối)
- Bước 0 (tự quyết): Pages root `frontend` ⇒ `frontend/functions/`; cookie đăng nhập đã host-only, không cần sửa; phát hiện OAuth Google/Facebook callback `/signin-*` nằm ngoài `/api/v1` ⇒ thêm cờ `OAUTH_CALLBACK_UNDER_API` + tin `X-Forwarded-Host` khi secret proxy hợp lệ. Q-23 (staging): dùng **Preview của Pages** làm môi trường thử thay vì dựng Cloud Run thứ 2 (miễn phí, đủ cho chuyển đổi này). Q-24: giả định Pages build từ Git (V31) — xác nhận ở hướng dẫn §0.
- File: tạo `frontend/functions/api/v1/[[path]].ts`, `frontend/functions/__tests__/proxy.test.ts` (5), `backend/WebApi/Security/ProxySecret.cs`, `WebApi.IntegrationTests/ProxySecretTests.cs` (5), `docs/v3/V3-04-HUONG-DAN-CLOUDFLARE.md`; sửa `Program.cs` (middleware proxy + cờ OAuth), `.env.example`, `frontend/tsconfig.json` (loại `functions` khỏi tsc Next), `frontend/.env.example` (tên biến sai `NEXT_PUBLIC_API_BASE_URL` ⇒ `NEXT_PUBLIC_API_URL`), `src/lib/__tests__/apiBase.test.ts` (`apiBase.ts` đã chấp nhận `/api/v1`, không cần sửa).
- Kiểm chứng: verify.ps1 PASS (BE 389/389; tsc 0; jest 340/340); `npm run build` PASS. `wrangler pages dev` **không chạy** (wrangler không có sẵn, không tự thêm package) — proxy kiểm bằng jest với `Request/Response` thật của Node 22.
- Việc chủ dự án: làm tuần tự `V3-04-HUONG-DAN-CLOUDFLARE.md` §1–§6 (đặt biến Pages + Cloud Run, thêm redirect URI OAuth, thử Preview, đổi Production, bật `REQUIRE_PROXY_SECRET`, rate limit Cloudflare).
- Effort task kế: V3-05 = M.

## TASK-V3-03 — Chặn chi phí + gia cố backend — ✅
- Ngày: 2026-10-07
- Commit: xem `git log --grep "V3-03"`
- Bước 0 (tự quyết, không dừng): tài liệu Google chỉ mô tả rõ XFF cho Load Balancer (`…,<client-ip>,<lb-ip>`); với Cloud Run gọi trực tiếp, GFE nối IP khách vào cuối ⇒ mặc định lấy **phần tử cuối**, nhưng làm vị trí **cấu hình được** (`CLOUD_RUN_XFF_HOPS`) để chủ dự án chỉnh không cần sửa code nếu kiểm thật khác. Lệnh kiểm + lọc log ở `V3-03-HUONG-DAN-CLOUD-RUN.md` §3.
- File: tạo `WebApi/Security/CloudRunClientIp.cs`, `WebApi.IntegrationTests/HardeningTests.cs` (4 test), `docs/v3/V3-03-HUONG-DAN-CLOUD-RUN.md`; sửa `Program.cs` (middleware IP sau `UseForwardedHeaders`, trước rate limiter), `ChatController.cs` (SSE lỗi = `{ errorCode: CHAT_PROVIDER_ERROR, traceId }` + ghi `app_error_logs`), `HealthController.cs` (`{ status }`), `.env.example`, `frontend/src/components/CanvasWrapper.tsx`; xoá `Application/DTOs/System/HealthResponse.cs` (hết dùng). `/admin/system/health` đã có sẵn DB + version — không cần sửa `SystemController`.
- Kiểm chứng: verify.ps1 PASS (BE 384/384, tsc 0, jest PASS); `npm run build` rồi `grep -rl "DevPass123\|dev@vitale.vn" frontend/out` ⇒ 0 file; `/health` chỉ có khoá `status` (integration test thay cho `curl localhost`).
- Lệch: bước `curl localhost:5000/health` chạy bằng integration test thay vì server thật.
- Việc chủ dự án: deploy BE + FE; chạy lệnh `gcloud run services update …` (§1 hướng dẫn); kiểm IP theo §3; kiểm `/health` và `?dev=1` theo §4.
- Effort task kế: V3-04 = H.

## TASK-V3-02 — Sửa trang Mã QR — ✅
- Ngày: 2026-10-07
- Commit: xem `git log --grep "V3-02"`
- Bước 0 (tự quyết, không dừng): nguyên nhân gốc tab "Lô mã" xác định bằng đọc code + test, không chạy UI: `GET /admin/qr/batches` ⇒ SELECT cột `archived_at` không có trên DB tạo bằng migration (V3-017, đã vá ở V3-01) ⇒ 500; `adminQr.ts` dùng `request` của site khách ⇒ lỗi không phải `AdminApiError` ⇒ hiện "Không kết nối được máy chủ" (V3-015). Thêm: drawer đọc `detail.summary` trong khi API trả `detail.token` ⇒ drawer luôn lỗi; BulkBar đọc `res.total` (API trả `totalRequested`).
- File: BE `QrDtos.cs` (+`token`, `qrUrl`, `ownerEmail`, `claimedAt`, `counts`), `QrTokenAdminService.cs` (đếm lô thật 1 truy vấn, email đầy đủ, lọc `expired`/email, tạo lô sinh mã thật, hết N+1), `QrController.cs` (`[RequirePasswordChanged]`), test `DollAdminTests` (+2). FE `adminQr.ts` (toàn bộ qua `adminFetch`), `adminApi.ts`, `app/admin/qr/page.tsx` (viết lại), `qr/BatchTable.tsx`, `TokenTable.tsx`, `TokenDrawer.tsx`, `BulkBar.tsx`, tạo `qr/qrStatus.ts`, `dolls/DollTokensTab.tsx` (chỉ tóm tắt + 2 nút), `dolls/StatusChip.tsx` (bỏ chip trạng thái mã trùng), xoá `dolls/RevokeDialog.tsx` (không còn dùng); test `qrStatus.test.ts`, `adminApi.test.ts` (đổi 1 test cũ theo hành vi mới của task).
- Kiểm chứng: verify.ps1 PASS (build 0; BE 380/380; tsc 0; jest PASS); `npm run build` PASS; grep chuỗi trạng thái thô trong `components/admin/*.tsx` ⇒ rỗng.
- Lệch so với task + lý do:
  - Bước 10 (audit `qr.export_with_email`): không có file xuất CSV nào chứa email ⇒ không có gì để ghi; không tự thêm cột email vào CSV.
  - Kiểm tay UI (`/admin/qr` thấy lô + tiến độ, chọn 2 mã ⇒ tải ZIP, chi tiết búp bê ⇒ tab Mã QR) **chưa làm** — chủ dự án kiểm sau deploy.
  - ZIP hiện không chứa ảnh QR (V3-019) — cần quyết định.
- FINDINGS: V3-003/004/008/014/015/016 ✅; mới V3-019.
- Việc chủ dự án: deploy BE + FE; mở `/admin/qr` kiểm 3 thao tác ở trên; trả lời V3-019 (thêm `QRCoder`?).
- Effort task kế: V3-03 = M.

## TASK-V3-01 — Nhập mã QR đã in — ✅
- Ngày: 2026-10-07
- Commit: xem `git log --grep "V3-01"`
- File: BE tạo `Domain/Entities/QrImportPreview.cs`, `Application/Services/QrImportCsvParser.cs`, `Application/DTOs/Admin/QrImportDtos.cs`, `Application/Interfaces/Services/IQrImportService.cs`, `Infrastructure/Services/QrImportService.cs`, migration `QrImportPreviews`, test `QrImportCsvParserTests` (7), `QrImportTests` (6); sửa `DollToken.cs` (+`AssignBatch`), `ApplicationDbContext.cs`, `QrController.cs`, `Program.cs`, `StaffAuditActions.cs` (`qr.import`). FE tạo `ImportDialog.tsx` + test (4); sửa `adminQr.ts`, `adminApi.ts` (2 câu lỗi), `app/admin/qr/page.tsx`.
- Kiểm chứng: verify.ps1 PASS (build 0 lỗi; BE 378/378; tsc 0; jest 330/330); `npm run build` PASS; migration áp lên DB dev OK; `Claude outputs/` không bị add.
- Lệch so với task + lý do:
  - Không dùng `ITokenService.cs` mới — hàm `HasValidSignature` đã có sẵn (V10).
  - Sửa thêm ngoài danh sách: `DollToken.cs` (cần hàm gắn lô), `StaffAuditActions.cs`, `adminApi.ts` (câu lỗi tiếng Việt), `GetCurrentStaffId` của `QrController` (V3-016 — đọc sai claim, cần cho luật "preview của chính nhân viên").
  - Migration thêm cột `archived_at` thiếu từ V27 + FK events→tokens trong model (V3-017) — không sửa thì commit lô bị 500.
  - `existsSameBatch` = mã cùng búp bê đã thuộc một lô bất kỳ; `conflict` = mã thuộc búp bê khác (lúc xem trước chưa biết tên lô).
  - Kiểm tay qua UI (chạy `nhap-vao-db.sql` rồi nhập qua dialog, quét mã KIỂM THỬ) **chưa làm** — integration test phủ cùng luồng trên Postgres thật. File `danh-sach-ma.csv` có 50 dòng mã (không thấy dòng thứ 51 "KIỂM THỬ" như task ghi) ⇒ xem trước sẽ là **50 mới**, không phải 51.
- FINDINGS mới: V3-014, V3-015 (🔴), V3-016 (✅), V3-017 (✅), V3-018.
- Việc chủ dự án: deploy backend (bật `RUN_MIGRATIONS_ON_STARTUP=true` 1 lần cho migration `QrImportPreviews`) + frontend; Neon tạo branch backup; nhập file theo mục 8 của task (mong đợi 50 mới); quét thử mã KIỂM THỬ rồi thu hồi.
- Effort task kế: V3-02 = M.

## TASK-V3-00 — Khảo sát + mốc đợt 3 — ✅
- Ngày: 2026-10-07
- Commit: xem `git log --grep "V3-00"`
- File: tạo `docs/v3/V3-00-REPORT.md`; sửa `PROGRESS.md`, `FINDINGS.md` (V3-012). Đưa cả thư mục `docs/v3/` vào git.
- Kiểm chứng: verify.ps1 PASS (build 0 lỗi, BE 365/365, tsc 0, jest 326/326); `git diff --stat -- backend frontend` rỗng.
- Lệch so với task: không.
- Việc chủ dự án: chạy lệnh `gcloud` (§4) và SQL (§5) trong báo cáo; xem Cloudflare Pages có Git integration không (§6).
- Effort task kế: V3-01 = H.
