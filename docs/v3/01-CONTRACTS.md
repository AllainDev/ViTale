# 01 — Hợp đồng đợt 3 (bổ sung cho `docs/v2/01-CONTRACTS.md` + `03-BO-SUNG.md`)

Quy ước giữ nguyên v2: lỗi trả `{ errorCode, message, traceId, details? }`; danh sách admin theo D16 `{ items, total, page, pageSize }`;
endpoint nhân viên dưới `/api/v1/admin/*` cần header `X-ViTale-Staff: 1` cho request không phải GET.

---

## Mã lỗi mới
| errorCode | HTTP | Khi nào | Task |
|---|---|---|---|
| `IMPORT_PREVIEW_EXPIRED` | 410 | `previewId` quá 15 phút hoặc đã commit | V3-01 |
| `IMPORT_FILE_INVALID` | 400 | File không đọc được / > 2 MB / > 1000 dòng / thiếu cột `token` | V3-01 |
| `CHAT_LOGIN_REQUIRED` | 401 | Khách chưa đăng nhập gọi `/chat/message` hoặc `/chat/stream` | V3-08 |
| `CHAT_DAILY_LIMIT_REACHED` | 403 | Hết lượt trong cửa sổ 24 h; `details: { limit, resetAt, isPremium }` | V3-08, V3-08.1 |
| `CHAT_EMAIL_UNVERIFIED` | 403 | Tài khoản thường chưa xác minh email gọi chat | V3-08.1 |
| `CHAT_IP_LIMIT_REACHED` | 429 | IP này đã có ≥ `CHAT_FREE_ACCOUNTS_PER_IP` tài khoản thường khác chat trong 24 h | V3-08.1 |
| `USER_ALREADY_PREMIUM` | 409 | Admin cấp Premium cho người đang có gói hiệu lực | V3-08.1 |
| `CHAT_MESSAGE_TOO_LONG` | 400 | Câu hỏi > `CHAT_MAX_INPUT_CHARS`; `details: { max }` | V3-08 |
| `CHAT_BUDGET_EXHAUSTED` | 503 | Hết ngân sách token toàn hệ thống trong ngày | V3-08 |
| `PROXY_REQUIRED` | 403 | Request tới backend thiếu/sai header proxy khi `REQUIRE_PROXY_SECRET=true` | V3-04 |
| `UPSTREAM_UNAVAILABLE` | 502/504 | Proxy không gọi được backend (do Pages Function trả, không lộ URL backend) | V3-04 |
| `DESTINATION_INCOMPLETE` | 400 | Công khai điểm đến khi thiếu tỉnh (`ProvinceCode`), câu chuyện EN hoặc VI, hoặc chưa có ảnh | V3-10 |
| `RADIUS_OUT_OF_RANGE` | 400 | Bán kính ngoài 50–5000 m | V3-10 |
| `COORDINATES_OUT_OF_RANGE` | 400 | Tọa độ ngoài lat 8–24 / lng 102–118 | V3-10 |
| `IMAGE_INVALID` | 400 | Ảnh không phải JPEG/PNG/WebP (kiểm chữ ký file trên R2, sai ⇒ xoá object) | V3-10 |
| `IMAGE_TOO_LARGE` | 400 | Ảnh > 8 MB; `details: { maxBytes }` | V3-10 |
| `IMAGE_VERIFY_FAILED` | 400 | Không tìm thấy object đã upload trên R2 | V3-10 |
| `REQUEST_EMAIL_FAILED` | — (chỉ log) | Gửi email xác nhận phiếu thất bại; ghi `app_error_logs` level Warning, phiếu vẫn 201 | V3-20 |

`GUEST_LIMIT_REACHED` (D14) **bỏ** — thay bằng `CHAT_LOGIN_REQUIRED` + `CHAT_DAILY_LIMIT_REACHED`.

## API mới / đổi
| Method & path | Ai | Mô tả | Task |
|---|---|---|---|
| POST `/api/v1/admin/qr/import/preview` | Manager | `multipart/form-data`: `file` (CSV), `productId`. Đọc cột `token` (hoặc `url_trong_qr` → lấy phần sau `#t=`). ⇒ `{ previewId, expiresAt, productId, productName, counts: { new, attach, existsSameBatch, conflict, invalidFormat, invalidSignature, duplicateInFile }, rows: [{ line, last6, result }] }` — **không trả chuỗi mã đầy đủ** | V3-01 |
| POST `/api/v1/admin/qr/import/commit` | Manager | `{ previewId, batchLabel, note? }` ⇒ `{ batchId, created, attached, skipped }` (1 transaction) | V3-01 |
| GET `/api/v1/admin/qr/tokens` | Manager | thêm trường `ownerEmail` (đầy đủ) bên cạnh `ownerEmailMasked` (giữ để không phá UI cũ) | V3-02 |
| GET `/api/v1/chat/quota` | ai cũng gọi | `{ mode: "guest_demo" \| "member_trial" \| "premium", limit, remaining, used, resetAt, isPremium }` — `guest_demo` ⇒ limit/remaining null; `premium` = gói Premium hoặc sở hữu búp bê (thay `owner`) | V3-08.1 |
| GET `/api/v1/quota/status` | ai cũng gọi | (Dương) `{ used, limit, remaining, windowStartedAt, windowResetsAt, isPremium, isRegistered, isAnonymous }` — cùng nguồn với `/chat/quota` | V3-08.1 |
| POST `/api/v1/quota/greeting` | ai cũng gọi | (Dương) `{ message, sessionId: null }` — chỉ gọi LLM khi đã đăng nhập VÀ hết lượt, tối đa 1 lần / 10 phút / tài khoản; còn lại trả câu cố định | V3-08.1 |
| POST `/api/v1/admin/users/{id}/premium` | Admin | `{ action: "grant" \| "revoke", plan?: "monthly" \| "yearly" }` — thay `AdminController` cũ (đã xoá); ghi audit `user.premium_granted` / `user.premium_revoked` | V3-08.1 |
| GET `/api/v1/destinations/provinces?lang=en\|vi` | công khai | `[{ provinceCode, name, destinationCount, coverThumbUrl, pins: [{ id, name, latitude, longitude }] }]` (`pins` thêm ở V3-12 cho ghim bản đồ toàn quốc) — chỉ điểm `is_published`; `Cache-Control: public, max-age=300` | V3-10 |
| GET `/api/v1/destinations/provinces/{provinceCode}?lang=` | công khai | `{ provinceCode, name, destinations: [{ id, name, placeType, latitude, longitude, radiusMeters, summary, story, images: [{ url, thumbUrl, width, height, alt, credit, license, sourceUrl }] }] }`; không có ⇒ 404 | V3-10 |
| GET/POST/PATCH `/api/v1/admin/checkpoints*` | Manager | thêm các trường của bảng dưới; PATCH `…/reorder` nhận `[{ id, sortOrder }]` | V3-10, V3-18 |
| GET `/api/v1/admin/checkpoints` | Manager | lọc thêm `provinceCode`, `isPublished`, `placeType`; `search` khớp cả `nameVi`; sắp theo thứ tự tỉnh rồi `sortOrder`; mỗi dòng có `provinceCode`, `slug`, `imageCount` | V3-18 |
| GET `/api/v1/admin/checkpoints/{id}` | Manager | chi tiết + `images: [{ id, url, thumbUrl, width, height, altVi, altEn, credit, license, sourceUrl, sortOrder }]`, `provinceCode`, `slug` | V3-18 |
| PATCH `/api/v1/admin/checkpoints/{id}` | Manager | thêm `latitude`, `longitude` — phải gửi **cùng nhau**, thiếu 1 ⇒ 400 `VALIDATION_ERROR` (trước đây PATCH bỏ qua tọa độ, V3-022) | V3-18 |
| POST `/api/v1/admin/checkpoints/import` | Manager | body = mảng 1–100 object theo định dạng `content/destinations/<tỉnh>/<slug>.json`; idempotent theo `slug` (đã có ⇒ `skipped`, không ghi đè); điểm mới `is_published=false`; ảnh chỉ nhận link `commons.wikimedia.org/wiki/File:` (tải 1600 + 480 px lên R2). Trả `{ created: [slug], skipped: [slug], errors: [{ slug, message }] }` | V3-11, V3-18 |
| POST `/api/v1/admin/regions/sync-provinces` | Manager | bảo đảm đúng 1 khu vực / tỉnh trong 34 tỉnh (`Domain/Constants/Provinces.cs`), gắn `province_code`, `sort_order` Bắc → Nam; khu vực cũ cùng tên được tái dùng. Trả `{ provinces, created }` | V3-18 |
| GET `/api/v1/admin/regions` · `…/regions/options` | Manager | thêm `provinceCode` | V3-18 |
| POST `/api/v1/admin/checkpoints/{id}/images` · DELETE `…/images/{imageId}` · PATCH `…/images/reorder` | Manager | ảnh điểm đến (presigned R2 như V08, prefix `destinations/`) | V3-10 |
| GET `/api/v1/gamification/status` | đã đăng nhập | thêm `memberSince` (ngày tạo traveler = ngày cấp hộ chiếu) và `firstChatAt` (lần chat đầu, `null` nếu chưa) — cho tem "Gặp Nàng Tấm" | V3-13 |
| GET `/api/v1/me/requests` | khách đã đăng ký | `[{ code, type, status, createdAt, updatedAt }]` — 20 phiếu mới nhất của mọi traveler gắn tài khoản hoặc gửi bằng email tài khoản; không có thì 401 `LOGIN_REQUIRED` | V3-15 |
| POST `/api/v1/auth/logout-all` | đã đăng nhập (tài khoản) | thu hồi mọi refresh token của tài khoản + xoá cookie ⇒ `{ success, revoked }` | V3-15 |
| POST `/api/v1/events` | ai cũng gọi (rate limit 60/phút/IP) | `{ name, sessionId, lang?, props? }` gửi bằng `sendBeacon` (`text/plain`). `name` ∈ `guide_open, demo_question, login, unlock, chat_message, destination_open, checkin_attempt`, khác ⇒ 400 `VALIDATION_ERROR`. Props chỉ nhận `mode, result, reason, province, device, source` (≤ 40 ký tự); `device` server tự suy từ User-Agent; quốc gia từ `CF-IPCountry`. Không lưu IP ⇒ 204 | V3-19 |
| GET `/api/v1/admin/reports/insights?from&to` | Manager | `{ sales: { claimed, claimsByDay, claimsByDoll, batches[{ label, doll, issued, claimed, rate, medianDaysToClaim }] }, funnel[{ step, sessions }], requests: { byType, byStatus, medianFirstResponseHours, over24hRate, overdue[{ id, code, type, createdAt, hoursWaiting }] }, checkins: { total, byProvince, topCheckpoints, attempts, rejected, reasons }, audience: { sessions, lang, country, device }, chat: { byDay[{ date, member, premium, tokens }], dailyTokenBudget, injectionFlags } }` | V3-19 |
| GET `/api/v1/admin/requests` | Manager / Admin | thêm `from`, `to` (YYYY-MM-DD, ngày VN, gồm cả ngày `to`) lọc theo ngày tạo | V3-20 |
| POST `/api/v1/internal/health/snapshot` | job GitHub (header `X-Health-Secret` = `HEALTH_SNAPSHOT_SECRET`, so sánh thời gian hằng; thiếu/sai/chưa đặt ⇒ 401; rate limit 10/phút) | đo mọi nguồn, lưu `health_snapshots`, ghi `job_runs`, kích dọn dẹp 24 h, mail khi mục chuyển đỏ ⇒ `{ createdAt, overall }` | V3-21 |
| GET `/api/v1/admin/system/health/detail` | Admin | `{ updatedAt, overall, items: [{ key, title, status: ok\|warn\|crit\|skip, summary, metrics, primary, note, lines }], history: { [key]: [{ t, status, v }] } (24 h), live: { gcHeapMb, workingSetMb, threadPoolQueue, threadPoolBusy, errorsPerMinute, uptimeSeconds, dbLatencyMs, status } }` — chỉ đọc DB | V3-21 |
| POST `/api/v1/admin/system/health/snapshot` | Admin | "Đo ngay" — như endpoint internal | V3-21 |
| GET `/health` (công khai) | — | chỉ `{ status }` + HTTP 200/503 (bỏ `database`, `version`, `timestamp`) | V3-03 |

## DB mới / đổi
**`checkpoints`** thêm (V3-10): `place_type` text not null default `'spot'` (CHECK in `spot|complex|town|vast`) · `summary_en` text null · `summary_vi` text null · `story_en` text null · `story_vi` text null · `sort_order` int not null default 0 · `is_published` bool not null default false · `sources` text null (mỗi dòng 1 URL). Ràng buộc bán kính: **50–5000** (thay 10–1000). Tọa độ CHECK lat 8–24, lng 102–118. V3-18 thêm `slug` text null + unique index lọc `ux_checkpoints_slug` (`slug IS NOT NULL`) — khoá idempotent của import.

**`checkpoint_images`** (V3-10): `id` uuid PK · `checkpoint_id` uuid FK CASCADE · `r2_key` text · `thumb_r2_key` text · `width` int · `height` int · `alt_en` text · `alt_vi` text · `credit` text not null · `license` text not null · `source_url` text null · `sort_order` int · `created_at`.

**`chat_daily_usage`** (V3-08): chỉ còn dùng dòng tổng toàn hệ thống theo ngày VN (ngân sách `CHAT_GLOBAL_DAILY_TOKENS`).

**`chat_quota_usage`** (Dương + V3-08.1): `traveler_id` PK · `daily_count` · `tokens_used` · `window_started_at` · `updated_at` — cửa sổ 24 h từ câu đầu, giữ chỗ nguyên tử bằng `INSERT … ON CONFLICT … WHERE`. **`premium_subscriptions`** (Dương). **`chat_ip_accounts`** (V3-08.1): PK (`ip_hash`, `traveler_id`) · `last_seen_at` — IP băm SHA-256 + `GUEST_IP_HASH_KEY`. Bảng `guest_chat_usage` (D14): ngừng ghi; xoá ở V3-09 sau khi hỏi chủ dự án.

**`analytics_events`** (V3-19): `id` uuid PK · `name` varchar(32) · `traveler_id` uuid null · `session_id` varchar(64) · `lang` varchar(5) null · `country` varchar(2) null · `props` jsonb default `{}` · `created_at`; index (`created_at`, `name`). Không IP / PII; dọn sau 90 ngày.

**`health_snapshots`** (V3-21): `id` · `created_at` · `overall` varchar(8) · `items` jsonb (mảng HealthItem) — giữ 7 ngày. **`job_runs`**: `id` · `job` varchar(40) · `started_at` · `finished_at` · `ok` · `detail` varchar(500) — giữ 30 ngày. **`health_counters`**: PK (`day` date UTC, `key` varchar(32)) · `count` — `email_sent`, `email_failed`, `rate_limited`, tăng bằng upsert nguyên tử.

**`qr_import_previews`** (V3-01): `id` uuid PK · `staff_id` uuid · `product_id` uuid · `payload` jsonb (danh sách mã hợp lệ) · `expires_at` · `committed_at` null. Dọn bản ghi quá hạn khi tạo mới.

## Biến môi trường mới
| Biến | Mặc định | Ở đâu | Task |
|---|---|---|---|
| `CHAT_GUEST_DAILY_LIMIT` | 3 | backend — khách chưa đăng nhập, theo IP | 2026-10-12 |
| `CHAT_MEMBER_DAILY_LIMIT` | 10 | backend | V3-08 |
| `CHAT_MAX_INPUT_CHARS` | 500 | backend | V3-08 |
| `CHAT_PREMIUM_DAILY_LIMIT` | 30 | backend | V3-08.1 |
| `CHAT_TOKENS_PER_QUESTION` | 5000 | backend — 1 lượt = bấy nhiêu token | V3-08.1 |
| `CHAT_QUOTA_WINDOW_HOURS` | 24 | backend | V3-08.1 |
| `CHAT_FREE_ACCOUNTS_PER_IP` | 3 | backend | V3-08.1 |
| `SEGMENTER_URL` | (rỗng = tắt) | backend — tách từ tiếng Việt cho câu trả lời MiniMax | V3-08.1 |
| `CHAT_GLOBAL_DAILY_TOKENS` | 400000 | backend | V3-08 |
| `PROXY_SHARED_SECRETS` | (rỗng) | backend — 1 hoặc 2 chuỗi cách bằng dấu phẩy (để xoay vòng) | V3-04 |
| `REQUIRE_PROXY_SECRET` | false | backend | V3-04 |
| `API_ORIGIN` | — | Cloudflare Pages (URL `*.run.app` của Cloud Run) | V3-04 |
| `PROXY_SECRET` | — | Cloudflare Pages (encrypted) | V3-04 |
| `NEXT_PUBLIC_API_URL` | — | đổi thành `/api/v1` sau V3-04 | V3-04 |
| `HEALTH_SNAPSHOT_SECRET` | — | backend + GitHub Secret | V3-21 |
| `HEALTH_CLOUD_RUN_VCPU` / `HEALTH_CLOUD_RUN_MEMORY_GIB` / `HEALTH_CLOUD_RUN_MAX_INSTANCES` | 1 / 0.5 / — | backend — tính % free tier, đỏ khi chạm trần instance | V3-21 |
| `CF_ANALYTICS_TOKEN`, `CF_ACCOUNT_ID`, `CF_ZONE_ID` | — | backend — token Cloudflare **chỉ đọc** Analytics | V3-21 |
| `HEALTH_ALERT_EMAIL` | = `REQUESTS_NOTIFY_EMAIL` | backend | V3-21 |
| `HEALTH_NEON_LIMIT_BYTES` / `HEALTH_EMAIL_DAILY_LIMIT` | 1 GiB / 500 | backend | V3-21 |
