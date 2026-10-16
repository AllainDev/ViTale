# V4 — Kiểm kê báo cáo bảo mật 13/10 & kế hoạch triển khai

- Bản 1 (14/10 09:50): kiểm trên `main` @ `34e50b3` + thử live nhẹ.
- Bản 2 (14/10 10:40): theo trả lời lần 1; thêm N4–N5.
- **Bản 3 (14/10 11:40)**: theo ảnh cấu hình Cloudflare + trả lời lần 2. Frontend là **Cloudflare Worker (static assets)**, không phải Pages ⇒ viết lại T7, giải thích lại N1. So sánh đủ phương án S2 (F.1). Thêm N6 (chấm vàng trên production thiếu dữ liệu).

- **Bản 4 (14/10 13:50)**: chốt E1–E5. T0 đã sửa trong working tree (chưa commit). Có sẵn `docs/v4/sql/0.5-nap-cham-vang.sql`. Phát hiện: snapshot **đã tự kích dọn dẹp mỗi 24 h** ⇒ T8 thu nhỏ.

- **Bản 5 (15/10)**: đã tách thành `TASK-V4-00` … `TASK-V4-28` (xem `README.md`). Đối chiếu: T0 = V4-00 · T4 = V4-01 · T2 = V4-02 · T5 = V4-03 · C1 = V4-04 · C2 = V4-05 · T3 = V4-06 · T1 = V4-07 · T6 = V4-08 · T7 = V4-09 · T8 = V4-10 · T9 = V4-11 · T10 = V4-12 · T11 = V4-13 · P1–P9 = V4-14 … V4-22 · T12 = V4-23 · T13 = V4-24 · T14 = V4-25 · T15 = V4-26 · T16 = V4-27 · kiểm tra tổng = V4-28. **Khi task và file này khác nhau, task thắng** (task được viết sau, đã đọc lại code).

---

## A. Kết quả kiểm kê từng mục

✅ đúng · 🟡 đúng một phần / đổi cách sửa · ❌ sai · ⏳ chưa kiểm được.

| ID | Báo cáo | Kết luận | Ghi chú khi kiểm lại | Mức sau kiểm |
|---|---|---|---|---|
| S1 | Pre-hijack qua liên kết OAuth | ✅ | `Callback` → `LinkOAuthProvider` đặt `IsEmailVerified=true`, giữ `PasswordHash`. `Register` đã gắn traveler của kẻ tấn công vào tài khoản ⇒ 2 traveler cùng trỏ 1 tài khoản. Nạn nhân vẫn đặt lại được mật khẩu qua "Quên mật khẩu". | Cao |
| S2 | `/chat/tts` mở công khai | ✅ / 🟡 | Không `[Authorize]`, không trừ lượt, 60 lần/phút/IP × 2.500 ký tự. Cách sửa của báo cáo (đọc theo `messageId`) làm hỏng giọng đọc song song với chữ. Chọn phương án ở F.1. | Cao |
| S3 | Request không cookie tạo traveler | ✅ (nặng hơn) | Middleware đứng trước rate limiter ⇒ cả request 429/404 cũng `INSERT`. Neon Free là 1 GB/project. | TB |
| S4 | Reset mật khẩu không thu hồi phiên | ✅ | | TB |
| S5 | Cookie `SameSite=None` ⇒ CSRF | ✅ / 🟡 | Đổi `Lax` là đủ; bỏ đề xuất header tuỳ biến. | TB |
| S6 | `vitale_session` thiếu `Secure`, không HSTS | ✅ | | TB |
| S7 | API không sau Cloudflare | ✅ | Proxy V3-04 viết theo kiểu **Pages Functions** (`frontend/functions/`), nhưng site deploy bằng `npx wrangler deploy --assets=out` (Worker chỉ có static assets) ⇒ thư mục `functions/` **không được đưa lên** ⇒ `vitale.com.vn/api/v1/*` = 404. | TB |
| S8 | Không khoá theo tài khoản; lộ email | ✅ | Chủ dự án: không chặn dò email, không khoá. | Bỏ |
| S9 | Lạm dụng gửi email | ✅ | Turnstile để sau. | TB |
| S10 | 50 mã QR thật để dạng rõ | ✅ | Thêm `nhap-vao-db.sql`, `gui-designer/`. | TB |
| S11 | Ảnh đại diện giữ EXIF | ❌ | FE đã vẽ lại 256 px qua `<canvas>`. | Bỏ |
| L1 | JWT trong body | ✅ | | Thấp |
| L2 | Cookie ẩn danh không ký | ✅ | | Bỏ |
| L3 | OAuth không `SignOutAsync` | ✅ (nâng) | Máy dùng chung: người sau mở `/api/v1/auth/callback` vào được tài khoản người trước. | TB |
| L4 | Challenge 2FA trong RAM | ✅ | Hết vấn đề khi `max-instances=1` (đã chốt). | Bỏ |
| L5 | Thiếu CSP, Permissions-Policy | ✅ | | Thấp |
| L6 | Token reset/xác minh lưu rõ | ✅ | | Thấp |
| L7 | PII trong log | ✅ | | Thấp |
| L8 | `/client-logs`, `/events` ghi DB ẩn danh | ✅ | | Bỏ |
| L9 | `SslMode=Prefer` | ✅ | | Thấp |
| L10 | Thư viện thừa | ✅ / ⏳ | | Thấp |
| L11 | File rác trong git | ✅ | Repo private; secret SMTP + Groq cũ đã bỏ. `test-jwt.cs` có JWT secret viết cứng — cần xác nhận khác production (0.3). | Thấp |
| P1 | API công khai không cache | ✅ / 🟡 | Lợi ích thật: bỏ `Set-Cookie` + nén. | Hiệu năng |
| P2 | Tài nguyên tĩnh nặng | ✅ | `bg-texture.png` không còn dùng. | Hiệu năng |
| P3 | Sync-over-async, email không dùng index | ✅ | | Hiệu năng |
| P4 | TTS không cache | ✅ | 3 câu demo + chấm vàng gọi TTS mỗi lượt xem. | Chi phí |
| P5 | Cold start, job nền | 🟡 | | Hiệu năng |
| Riêng tư | Anonymize thiếu chat/check-in/phiếu | ✅ | | TB |

### Phát hiện mới

| ID | Vấn đề | Mức |
|---|---|---|
| N1 | Workflow `health-snapshot` gọi `vitale.com.vn/api/v1/...` — địa chỉ **không tồn tại** (xem S7) ⇒ 404 ⇒ thất bại mỗi lần. Không ảnh hưởng khách; tốn phút GitHub Actions. Chi tiết F.2. | TB |
| N2 | Facebook không trả email ⇒ tài khoản email rỗng; người thứ hai ⇒ 500. Chi tiết F.4. | TB |
| N3 | `Callback` gắn tài khoản OAuth mới vào traveler đã thuộc tài khoản khác. | TB |
| N4 | FE đọc `data.code`/`data.error`, backend trả `errorCode`/`message` ⇒ gần như mọi lỗi đăng nhập/đăng ký hiện câu chung; lỗi validate tiếng Anh thô; lỗi OAuth bị nuốt. | TB |
| N5 | Không có nút "Gửi lại email xác minh" cho khách. | TB |
| N6 | **Chấm vàng (nón/áo) trên production không có dữ liệu**: `GET /api/v1/chat/accessory/{nonBaTam,aoTuThan}` (vi + en) trả `404 No KB row` (kiểm 14/10). FE khi 404 chuyển sang hỏi AI ⇒ khách bị bắt đăng nhập; người đã đăng nhập mất 1 lượt hỏi + tiền AI + tiền giọng. Nguyên nhân: `scripts/insert_accessories_v329e.sql` chỉ chạy ở máy dev, chưa chạy trên Neon. | TB |

---

## B. Stack deploy (đã đối chiếu repo + ảnh dashboard 14/10)

| Thành phần | Thực tế | Giới hạn free cần nhớ |
|---|---|---|
| Frontend | Next.js 16 static export. **Cloudflare Worker `vitale`** (Workers Builds nối GitHub `AllainDev/ViTale`, nhánh `main`, Root `frontend`, build `npm ci && npm run build`, deploy `npx wrangler deploy --assets=out --name vitale --compa…`). Biến build: `NEXT_PUBLIC_API_URL=https://api.vitale.com.vn/api/v1`, `NODE_VERSION=22`. `_headers` được Worker static assets hỗ trợ. | Request tới file tĩnh: **miễn phí, không giới hạn**. Request chạy code Worker: ~100.000/ngày; vượt ⇒ 429 (không tính tiền). |
| Backend | .NET 10 container trên **Cloud Run** `vitale-api` · `asia-southeast1` · `min=0`, `max` → **1** (đã chốt), `concurrency=80`. Deploy `gcloud run deploy … --source backend`; migration chạy riêng trước. | 2 triệu request, 180.000 vCPU-giây, 360.000 GiB-giây/tháng. |
| DB | **Neon** Free | 100 CU-giờ/project/tháng (hết ⇒ DB tạm dừng tới kỳ sau); 1 GB; ngủ sau 5 phút. |
| File | **R2** | 10 GB. |
| AI | MiniMax chat + TTS (MP3 64 kbps mono) — gói trả trước | Hết tiền nạp ⇒ chat và giọng ngừng cho mọi người. |
| Email | Gmail SMTP | ~500 thư/ngày. |
| Job | GitHub Actions (repo private) | 2.000 phút/tháng; mỗi job làm tròn lên 1 phút. |

---

## C. Kế hoạch triển khai

Nguyên tắc: không đổi link QR `/scan#t=`, `DOLL_TOKEN_HMAC_SECRET`, định dạng token. Mỗi task = 1 commit trên `main`, qua `scripts/verify.ps1`. Có migration ⇒ tạo nhánh Neon trước. Push `main` = FE tự lên production ⇒ ghi rõ thứ tự deploy FE/BE.

### Đợt 0 — Việc tay của chủ dự án (~1 giờ)

| # | Việc | Cách làm / kiểm |
|---|---|---|
| 0.1 | S10 — gỡ mã QR | Xoá khỏi Project claude.ai: `danh-sach-ma.csv`, `ViTale-QR-lo01-NangTam-gui-designer.zip`, `KIEM-THU-*.png`. Nén `Claude outputs/qr-lo-01-nang-tam/` thành 7-Zip có mật khẩu, cất ngoài repo, xoá bản rõ. Nhắn designer xoá bản họ giữ. |
| 0.2 | Tạm tắt workflow (N1) | GitHub → repo `AllainDev/ViTale` → tab **Actions** → cột trái bấm **health-snapshot** → nút **`···`** góc phải → **Disable workflow**. Workflow ngừng tự chạy; không xoá gì; bật lại bằng **Enable workflow**. Kiểm Billing: Settings tài khoản → Billing and licensing → Usage. Bước này thừa nếu T0 được làm ngay. |
| 0.3 | Đo hiện trạng | Neon SQL: `select count(*) total, count(*) filter (where is_anonymous) anon, count(*) filter (where is_anonymous and created_at > now() - interval '1 day') anon_24h from travelers;` · `select count(*) from passport_accounts where email = '';` · `select topic, language from hanoi_knowledge where topic ilike '%nón%' or topic ilike '%áo%' or topic ilike '%ruột tượng%';` · MiniMax console: ký tự TTS/ngày. Xác nhận `JWT_SECRET` production khác chuỗi trong `test-jwt.cs`. |
| 0.4 | Cloud Run 1 máy (đã chốt) | `gcloud run services update vitale-api --region asia-southeast1 --max-instances=1` (hoặc Console → Edit & deploy → Revision scaling → Maximum = 1). |
| 0.5 | N6 — nạp dữ liệu chấm vàng (đã chốt) | Neon → (tuỳ chọn) Branches → Create branch làm bản sao lưu → SQL Editor → dán **toàn bộ** `docs/v4/sql/0.5-nap-cham-vang.sql` → Run. File = nguyên văn 4 câu `INSERT` của `scripts/insert_accessories_v329e.sql`, **không** `DELETE` (giữ 3 chủ đề cũ), chạy lại không bị trùng. Câu `SELECT` cuối phải ra 4 dòng. Kiểm thêm: mở web, chạm chấm vàng nón/áo khi chưa đăng nhập ⇒ có câu trả lời, không bị bắt đăng nhập. |
| 0.6 | `HEALTH_SNAPSHOT_SECRET` (cho T0) | Xem hướng dẫn mục G. |

### Đợt 1 — Lỗi Cao + lỗi khách gặp trực tiếp (~2,5 ngày công)

**T0 · N1 — Sửa workflow ngay** · Effort **L** · 1 file
- `health-snapshot.yml`: URL → `https://api.vitale.com.vn/api/v1/internal/health/snapshot` (backend có sẵn endpoint); lịch `17 */12 * * *` (2 lần/ngày, phút 17 tránh giờ GitHub dồn việc) ⇒ ~60 phút Actions/tháng, Neon thức thêm ~10 phút/ngày.
- **Trạng thái**: đã sửa `.github/workflows/health-snapshot.yml` trong working tree (URL + lịch `17 */12 * * *` = 07:17 và 19:17 giờ VN + chú thích). Chủ dự án commit + push **sau** khi làm 0.6.
- Cần GitHub Secret `HEALTH_SNAPSHOT_SECRET` = biến cùng tên trên Cloud Run (0.6). Kiểm: Actions → health-snapshot → **Run workflow** ⇒ xanh; trang admin Sức khoẻ có số liệu. Endpoint đã có trên production (gọi không mật khẩu ⇒ 401, kiểm 14/10).
- Hệ quả đã biết: ô "Job nền" ở trang Sức khoẻ sẽ báo **vàng "trễ"** vì `JobsProbe` vẫn chờ snapshot mỗi 10 phút ⇒ sửa ở T8 (1 dòng backend). Dọn dẹp 24 h vẫn chạy: `HealthSnapshotService` tự gọi `MaintenanceCleanupService` khi lần dọn trước đã quá 24 h.
- Khi T7 bật `REQUIRE_PROXY_SECRET=true`, đổi URL lại `vitale.com.vn` (ghi trong T7).

**T1 · S2 + P4 — TTS: phải đăng nhập + trần theo người/toàn hệ thống; câu cố định dùng MP3 làm sẵn** · Effort **M** · migration 1 cột
- BE `/chat/tts`: traveler **đã đăng ký**, không ⇒ `401 TTS_LOGIN_REQUIRED`. Đếm ký tự (sau `SpeechText.ForSpeech`) vào bảng có sẵn `chat_daily_usage` (thêm cột `tts_chars int not null default 0`, ngày theo giờ VN như chat; dòng `GlobalTravelerId` = tổng). SQL nguyên tử `INSERT … ON CONFLICT DO UPDATE … WHERE tts_chars + @n <= @cap RETURNING` cho người rồi cho toàn hệ thống; toàn hệ thống vượt ⇒ trả lại phần của người; vượt ⇒ `429 TTS_BUDGET_EXHAUSTED`. Trần env `TTS_DAILY_CHARS_PER_USER=20000`, `TTS_GLOBAL_DAILY_CHARS=300000`. **Không lưu file** câu trả lời AI ở đâu cả.
- FE:
  - `src/content/staticSpeech.ts`: bảng `câu → /audio/tts/<tên>.mp3` cho 3 câu demo × EN/VI **và** 2 chấm vàng × EN/VI (đã chốt). `fetchTts` tra bảng trước, có ⇒ dùng file tĩnh, không gọi API.
  - `fetchTts` gặp `429 TTS_BUDGET_EXHAUSTED` ⇒ hiện **1 dòng nhỏ** dưới câu trả lời "Giọng đọc hôm nay đã hết, mai dùng tiếp — chữ vẫn hiện đủ" / EN tương ứng (đã chốt), không hiện lại cho các câu sau cùng ngày.
- Script `frontend/scripts/gen-static-tts.mjs` (chạy tay): đăng nhập production bằng `dev@vitale.vn`, lấy chữ demo từ `content/demoChat.ts` và chữ chấm vàng từ `GET /chat/accessory/...` (cần 0.5 xong), cắt câu bằng đúng `sentenceCut` của `lib/tts.ts`, gọi `/chat/tts` production, lưu MP3 + sinh bảng. Chạy lại khi sửa câu demo, nội dung chấm vàng, hoặc đổi giọng `MINIMAX_TTS_VOICE`.
- Kiểm: integration test — khách ⇒ 401; vượt 20.000 ⇒ 429; toàn hệ thống vượt ⇒ 429 và phần người được trả lại; 2 request song song không vượt trần. Jest: giả lập stream từng ký tự 4+6 câu cố định ⇒ mọi đoạn `feedSpeech` gửi đều có trong bảng tĩnh. Tay: khách bấm 3 chip + 2 chấm vàng ⇒ có giọng, tab Network không có `/chat/tts`.
- Deploy: FE (push) **trước** ⇒ migration ⇒ BE.

**T2 · S1 + L3 + N2 + N3 — Sửa luồng OAuth** · Effort **M**
- `PassportAccount.ClaimByOAuth`: tài khoản **chưa xác minh** ⇒ `PasswordHash = null`, xoá token xác minh, liên kết; `AccountSessionRevoker.RevokeAllAsync`; gỡ liên kết traveler cũ do người đăng ký trước để lại.
- Map `email_verified` của Google; `"false"` ⇒ `error=email_unverified`.
- N2 (đã chốt): Facebook không trả email ⇒ không tạo tài khoản, redirect `error=email_required` ⇒ FE báo "Tài khoản Facebook của bạn không chia sẻ email. Hãy cho phép chia sẻ email, hoặc đăng nhập bằng Google / email." (EN tương ứng).
- N3: chỉ `LinkAccount` khi traveler hiện tại ẩn danh; ngược lại tạo traveler mới.
- L3: `SignOutAsync(Cookies)` sau `Callback`; `ClearAuthCookies` xoá `.AspNetCore.Cookies`; `Login(provider)` chỉ nhận `Google`/`Facebook`.
- FE `auth/callback`: có `?error=` ⇒ hiện thông báo (bộ thông báo T5) + nút quay lại đăng nhập.
- Kiểm: integration test kịch bản S1, N3, gọi lại `/auth/callback` sau đăng xuất. Tay: Google + Facebook trên production.

**T3 · S3 + P1 — Chỉ tạo traveler ẩn danh khi cần** · Effort **M**
- Middleware chỉ đọc cookie; `BaseController.CurrentTraveler` tạo khi thật sự cần (không JWT, không cookie) + ghi cookie; `TryGetTraveler()` không tạo.
- Dọn traveler ẩn danh > 30 ngày, không có dữ liệu ở **mọi** bảng tham chiếu (lấy từ `pg_constraint`) trong `MaintenanceCleanupService.RunOnceAsync`. Sau deploy: nhánh Neon ⇒ chạy 1 lần ⇒ báo số dòng.
- Kiểm: GET công khai không `Set-Cookie`, `count(travelers)` không đổi; check-in ẩn danh vẫn chạy; đăng ký mang dữ liệu sang; dọn không xoá traveler có check-in.

**T4 · S4 — Reset mật khẩu thu hồi phiên** · Effort **L**

**T5 · N4 + N5 — Thông báo lỗi đăng nhập/đăng ký rõ ràng, song ngữ** · Effort **M** (đã chốt; chỉ đổi thông báo, luồng đăng nhập giữ nguyên)
- Lỗi do người dùng ⇒ nói rõ cần làm gì; lỗi hệ thống (5xx, mã lạ) ⇒ "Hệ thống đang bận, vui lòng thử lại sau" / "Something went wrong on our side…", không lộ chi tiết.
- FE: hàm chung `authErrorMessage(res, data, lang)` đọc `errorCode`; chuỗi EN + VI trong `lib/locales`. Dùng ở `AuthScreen`, `forgot-password`, `reset-password`, `verify-email`, `auth/callback`, đổi mật khẩu trong `ProfileScreen`.
- Mã: `AUTH_INVALID_CREDENTIALS` · `AUTH_EMAIL_NOT_VERIFIED` (+ nút **Gửi lại email xác minh**) · `AUTH_ACCOUNT_LOCKED` · `AUTH_EMAIL_TAKEN` (+ link Đăng nhập / Quên mật khẩu) · `AUTH_TOKEN_INVALID` · `RATE_LIMIT_EXCEEDED` (kèm số giây) · `VALIDATION_ERROR` theo trường · OAuth `access_denied`, `auth_failed`, `email_required`, `email_unverified` · mất mạng.
- BE: tách `AUTH_EMAIL_INVALID` / `AUTH_EMAIL_DOMAIN_INVALID` khỏi `VALIDATION_ERROR` chung (giữ HTTP 400).
- FE kiểm trước khi gửi theo `PasswordRules` (≥ 10 ký tự, hoa, thường, số, ký tự đặc biệt; ≤ 128), hiện điều kiện còn thiếu bằng ngôn ngữ trang.
- Kiểm: Jest bảng mã (mỗi mã có EN + VI; 500 ⇒ câu chung). Tay: từng lỗi trên trang EN và VI.

### Đợt 2 — Cấu hình & chi phí nền (~2 ngày công)

**T6 · S5 + S6 — Cookie và HSTS** · Effort **L**
- `vitale_jwt`, `vitale_refresh_token` ⇒ `SameSite=Lax`; `vitale_session` ⇒ `Secure` ngoài Development. HSTS `max-age=86400` ⇒ ổn 1 tuần nâng `31536000`, chưa `includeSubDomains`.

**T7 · S7 — Proxy API qua Worker (làm lại V3-04 cho đúng kiểu Worker)** · Effort **M**
- Chuyển `frontend/functions/api/v1/[[path]].ts` thành `frontend/worker/` (giữ nguyên logic `onRequest` + test): `export default { fetch(req, env) { /api/v1/* ⇒ onRequest; còn lại ⇒ env.ASSETS.fetch(req) } }`.
- Thêm `frontend/wrangler.jsonc`: `name: "vitale"`, `main: "worker/index.ts"`, `compatibility_date: "2026-10-05"` (đúng lệnh deploy hiện tại `npx wrangler deploy --assets=out --name vitale --compatibility-date=2026-10-05`), `assets: { directory: "./out", binding: "ASSETS", run_worker_first: ["/api/*"] }` ⇒ chỉ request `/api/*` chạy code Worker (tính vào 100.000/ngày); file tĩnh vẫn miễn phí không giới hạn.
- Dashboard: Deploy command → `npx wrangler deploy`. `API_ORIGIN`, `PROXY_SECRET` đặt ở **Settings → Variables and Secrets (runtime)** — khác ô "Variables and secrets" của phần Build.
- Health probe Cloudflare: đổi truy vấn `pagesFunctionsInvocationsAdaptiveGroups` ⇒ dữ liệu Workers (`workersInvocationsAdaptive`, lọc script `vitale`).
- `_headers`: bỏ dòng `https://:project.pages.dev/*` (không còn tác dụng); tắt route `*.workers.dev` ở tab Domains nếu đang bật (tránh Google index trùng).
- Rồi các bước 2–6 của `docs/v3/V3-04-HUONG-DAN-CLOUDFLARE.md` §4 (OAuth redirect URI, thử preview, đổi `NEXT_PUBLIC_API_URL=/api/v1` ở biến **Build**, `REQUIRE_PROXY_SECRET=true`, sau 7 ngày gỡ `api.`) + đổi URL workflow về `vitale.com.vn`. Khách bị đăng xuất 1 lần.
- Kiểm: `curl https://vitale.com.vn/api/v1/collections` = 200; chat stream chữ hiện dần qua proxy; trang tĩnh không tính request Worker (tab Metrics).

**T8 · P5 — Khớp trang Sức khoẻ với lịch 12 giờ** · Effort **L** (thu nhỏ từ M)
- Không cần endpoint mới: `HealthSnapshotService` đã tự chạy dọn dẹp khi quá 24 h; Premium hết hạn đã được lọc theo thời gian lúc đọc (`GetActiveByTravelerAsync(…, now)`), job 5 phút chỉ cập nhật trạng thái ⇒ chạy thất thường không ảnh hưởng khách.
- `JobsProbe`: chu kỳ snapshot `TimeSpan.FromHours(12)`, nhãn "Đo sức khoẻ (12 giờ)". Bỏ `AddHostedService<MaintenanceCleanupService>` (trùng với đường snapshot). Giữ `SubscriptionExpirationBackgroundService`.
- Kiểm: unit test `JobsProbe` — snapshot cách 11 giờ ⇒ OK, cách 25 giờ ⇒ vàng.

**T9 · P1 — Nén phản hồi API** · Effort **L** (không nén `text/event-stream`).

**T10 · P2 — Giảm tải tĩnh** · Effort **M**
- `nangtam.v2.glb` (meshopt + WebP, giữ shape key + clip `Hello`/`No`); nền SVG ⇒ WebP (so bằng mắt); xoá `bg-texture.png`; `_headers` `/models/*`, `/images/*`, `/audio/*` ⇒ `max-age=2592000` (MP3 làm sẵn ở T1 cũng được trình duyệt giữ lại); luật "đổi file = đổi tên".

**T11 · S9 — Chống lạm dụng email (chưa Turnstile)** · Effort **M**
- Bỏ tên người nhập khỏi thư gửi cho họ; trần 3 thư/địa chỉ nhận/24 h cho `/requests`, `/auth/register`, `/auth/resend-verification`.

### Đợt 3 — Dọn dẹp & riêng tư (~2 ngày công)

| Task | Nội dung | Effort |
|---|---|---|
| T12 · P3 | Resolve traveler 1 lần/request; chuẩn hoá email chữ thường + migration (tìm trùng trước). | M |
| T13 · L1, L7, L9, L10, L11 | Bỏ JWT khỏi body; bỏ email khỏi log; `SslMode.Require`; gỡ 3 thư viện; `git rm` file rác. | M |
| T14 · L5 | `Permissions-Policy`; bỏ `X-XSS-Protection`. | L |
| T15 · L6 | Băm token reset/xác minh. | M |
| T16 · Riêng tư | `Anonymize` xoá chat, check-in/tem, ẩn liên hệ trong phiếu; xoá chat + GPS quá 12 tháng; cập nhật `/privacy` EN/VI. | M |
| Không làm | S8, S11, L2, L4, L8, Turnstile (sau), cache biên P1. | — |

### Thứ tự

```
Đợt 0 (tay) ─► T0 ─► T4 ─► T2 ─► T5 ─► T3 ─► T1     (T1 cần 0.5)
               T6 ─► T7 ─► T8 ─► T9 ─► T10 ─► T11
               T12 … T16
```

---

## D. Quyết định đã chốt

| # | Nội dung | Trả lời |
|---|---|---|
| Q1 | Deploy FE | Build tự động từ Git (thực tế là Cloudflare Worker static assets, ảnh 14/10). |
| Q2 | Repo | Private, từng public; secret SMTP + Groq cũ đã bỏ. |
| Q3 | MiniMax | Trả trước. Khách: 3 câu demo có trả lời + giọng, không hỏi được câu khác. |
| Q4 | Trần TTS | 20.000 ký tự/người/ngày; 300.000/ngày toàn hệ thống. |
| Q6 | Lỗi đăng nhập/đăng ký | Không chặn dò email, không khoá; lỗi người dùng hiện rõ, lỗi server không lộ chi tiết; luồng đăng nhập giữ nguyên. |
| Q7 | Turnstile | Để sau. |
| Q8 / E4 cũ | Cloud Run | `max-instances=1`. |
| Q9 | Riêng tư | Giữ chat/GPS 12 tháng; xoá tài khoản xoá cả tem. |
| Q10 | Thư mục | `docs/v4/`, tách TASK cho MiniMax. |
| E2 cũ | Chấm vàng cho khách | Có giọng, bằng MP3 làm sẵn. |
| E5 cũ | Đo sức khoẻ | 12 giờ/lần. |
| E6 cũ | Hết giọng trong ngày | Hiện 1 dòng nhỏ. |
| E1 | Lệnh deploy hiện tại | `npx wrangler deploy --assets=out --name vitale --compatibility-date=2026-10-05`. |
| E2 | Facebook không có email | Không tạo tài khoản, chỉ hiện thông báo rõ. |
| E3 | Dữ liệu chấm vàng | Chạy 4 câu `INSERT` trên Neon, giữ 3 chủ đề cũ (hiểu "Có" là đồng ý cả hai). |
| E4 | Secret health | Agent viết hướng dẫn kiểm (mục G), chủ dự án làm. |
| E5 | Sửa workflow | Đồng ý — đã sửa (T0), chủ dự án commit/push. |

## E. Còn cần trả lời

Không còn câu chặn. Chờ chủ dự án: làm Đợt 0 (đặc biệt 0.5, 0.6), commit/push T0, và báo các con số ở 0.3.

---

## F. Phân tích chi tiết

### F.1 — S2: so sánh đủ các phương án

Số liệu: MP3 64 kbps mono = 8 KB/giây; ~14 ký tự/giây ⇒ ~0,57 KB/ký tự. Câu trả lời AI mỗi người nghe **1 lần** khi nó hiện ra (không có nút phát lại — quyết định 11/10); người khác không bao giờ nhận đúng câu đó.

Gốc của lỗi S2: **kẻ xấu gọi thẳng API** bằng curl/script với văn bản tuỳ ý, không qua giao diện. Mọi biện pháp đặt ở trình duyệt đều bị bỏ qua.

| Phương án | Chặn được S2? | Tiết kiệm tiền | Lưu trữ | Hậu quả / rủi ro |
|---|---|---|---|---|
| A. Giữ như hiện tại | ❌ | — | 0 | 1 IP đốt ~150.000 ký tự/phút; hết tiền nạp ⇒ chat + giọng ngừng cho mọi người. |
| B. Cache ở **trình duyệt** người dùng | ❌ (kẻ xấu không dùng cache) | Câu AI: **~0** (nghe 1 lần). Câu demo: chỉ khi cùng người quay lại; mỗi khách mới vẫn tốn tiền. | 0 phía mình | `POST` không được trình duyệt cache sẵn ⇒ phải viết thêm code (IndexedDB) mà gần như không lợi gì. API vẫn phải mở cho khách để phát demo ⇒ lỗ hổng còn nguyên. |
| C. Cache trên **R2** mọi câu | ❌ (tự nó không chặn) | Câu AI ~0 | Tới ~170 MB/ngày ở mức trần ⇒ đầy 10 GB sau ~2 tháng | Tốn lưu trữ mà không đổi được gì. Loại. |
| **D. Bắt đăng nhập + trần theo người + trần toàn hệ thống** (chọn) | ✅ | Chi phí tối đa có trần: 300.000 ký tự/ngày | 0 | Xem danh sách hậu quả bên dưới. |
| **E. MP3 làm sẵn cho câu cố định** (chọn, đi kèm D) | ✅ (khách không cần gọi API nữa) | 100% cho demo + chấm vàng | ~3 MB file tĩnh (chi tiết dưới) | Phải chạy lại script khi đổi nội dung/giọng. |

E thực chất **chính là "cache ở phía người dùng"** làm đúng cách: file nằm trên Cloudflare (miễn phí, không giới hạn), trình duyệt giữ lại theo `Cache-Control` (T10), và không cần mở API cho khách.

Hậu quả của D + E (đã cân nhắc):
1. Khách chưa đăng nhập chỉ nghe được giọng ở 3 câu demo + 2 chấm vàng — đúng yêu cầu.
2. Người dùng chạm 20.000 ký tự/ngày (≈ 20 câu trả lời dài; tài khoản thường chỉ 5 câu/ngày nên gần như không chạm) ⇒ mất giọng tới 0 giờ, chữ vẫn đủ, có dòng nhắc.
3. Nếu nhiều tài khoản cùng dùng hết 300.000 ký tự/ngày ⇒ **mọi người** mất giọng tới 0 giờ (chat chữ vẫn chạy). Mỗi tài khoản phải xác minh email, mạng miễn phí tối đa 3 tài khoản/IP ⇒ khó đốt hết.
4. Mỗi câu đọc thêm 2 lệnh ghi nhỏ vào DB (~10–16 lệnh/câu trả lời): không đáng kể, không làm Neon thức thêm (lúc đó đang chat).
5. Đổi nội dung demo/chấm vàng hoặc đổi giọng mà quên chạy script ⇒ câu đó im lặng với khách (người đăng nhập vẫn nghe qua API).
6. Thứ tự deploy: FE trước BE, nếu không khách mất giọng demo trong lúc chờ.

**Có nặng web không (chấm vàng + demo)?** Demo ~1.300 ký tự ≈ 0,7 MB; chấm vàng 4 câu trả lời (832–1.111 ký tự mỗi câu) ≈ 2,3 MB. Tổng ~3 MB, cắt theo từng câu (~40–80 KB/file). **Không tải khi mở trang** — chỉ tải câu đang được đọc khi khách bấm chip/chấm vàng, và chỉ 1 lần (lần sau trình duyệt dùng lại). File tĩnh trên Cloudflare miễn phí, không tính request.

### F.2 — N1: vì sao lỗi, ảnh hưởng gì

- **Là gì**: máy của GitHub cứ 10 phút gửi 1 request tới `https://vitale.com.vn/api/v1/internal/health/snapshot` (kèm mật khẩu `X-Health-Secret`). Backend đo DB, email, Cloud Run, R2… rồi lưu cho trang admin **Sức khoẻ hệ thống** và gửi mail cảnh báo nếu có gì sắp vượt hạn mức.
- **Vì sao lỗi (không phải bị chặn)**: địa chỉ `vitale.com.vn/api/v1/...` chỉ có khi proxy V3-04 chạy. Proxy được viết theo kiểu *Pages Functions* (thư mục `frontend/functions/`), nhưng site của bạn là **Worker** deploy bằng `wrangler deploy --assets=out` — lệnh này chỉ đưa thư mục `out` lên, bỏ qua `functions/`. ⇒ Cloudflare trả 404 ⇒ `curl -f` báo lỗi sau 3 giây ⇒ GitHub gửi mail "Run failed". Backend không hề nhận được request.
- **Ảnh hưởng web**: không ảnh hưởng khách. Chỉ trang Sức khoẻ không có số liệu và không có mail cảnh báo tự động.
- **Kinh phí**: repo private ⇒ mỗi lần chạy tính tròn 1 phút ⇒ ~4.300 phút/tháng > 2.000 free. Không gắn thẻ ⇒ hết phút thì GitHub chặn Actions tới tháng sau (0 đồng). Có thẻ ⇒ có thể bị tính tiền tuỳ ngân sách ⇒ xem Billing (0.2).
- **Sửa**: T0 trỏ thẳng `api.vitale.com.vn` + 12 giờ/lần ⇒ ~60 phút/tháng; Neon thức thêm ~10 phút/ngày (~1,25 CU-giờ/tháng ở 0,25 CU). Sau T7 đổi lại về `vitale.com.vn`.

### F.3 — `max-instances`

Đã chốt **1** — lý do và cách nâng lên 2 ở bản 2. Kèm theo: bỏ task L4.

### F.4 — Facebook không có email

Đăng nhập Facebook **chạy bình thường với tài khoản Facebook có email** (đa số). Trường hợp hỏng: tài khoản Facebook đăng ký bằng **số điện thoại** không gắn email, hoặc người dùng bỏ quyền chia sẻ email ở màn hình Facebook. Khi đó Facebook không trả email ⇒ code tạo tài khoản với email rỗng `""`. Người đầu tiên vào được; **người thứ hai** cũng email rỗng ⇒ trùng chỉ mục duy nhất của cột email ⇒ lỗi 500, không đăng nhập được.

| | Chặn + báo rõ (đề xuất) | Cho vào không cần email |
|---|---|---|
| Sửa | Nhỏ: báo "Tài khoản Facebook của bạn không chia sẻ email — hãy cho phép email hoặc dùng Google / email" | Lớn: cột email cho phép rỗng (migration) + sửa mọi chỗ dùng email (tìm tài khoản, admin, xuất CSV, phiếu yêu cầu) |
| Người dùng mất gì | Phải chọn cách đăng nhập khác | Không có email ⇒ không quên mật khẩu, không nhận thư phiếu yêu cầu, admin khó hỗ trợ |

---

## G. Hướng dẫn 0.6 — kiểm và đặt `HEALTH_SNAPSHOT_SECRET`

Mật khẩu này phải **giống hệt nhau** ở 2 nơi: GitHub (workflow gửi đi) và Cloud Run (backend so sánh). Không nơi nào cho xem lại giá trị, nên cách chắc chắn nhất là **đặt mới cả hai** bằng cùng một chuỗi.

**Bước 1 — Xem đã có chưa (không lộ giá trị)**
- GitHub: `github.com/AllainDev/ViTale` → **Settings** (của repo) → **Secrets and variables** → **Actions** → tab **Secrets** → mục *Repository secrets*: có dòng `HEALTH_SNAPSHOT_SECRET` không.
- Cloud Run: Cloud Shell (biểu tượng `>_` góc trên Console) chạy:
  `gcloud run services describe vitale-api --region asia-southeast1 --format=yaml | grep -A2 "name: HEALTH_SNAPSHOT_SECRET"`
  - Không ra gì ⇒ chưa đặt.
  - Ra dòng `value: …` ⇒ đặt dạng biến thường (**đừng chụp/dán dòng value cho ai**).
  - Ra `valueFrom: secretKeyRef` ⇒ đặt qua Secret Manager ⇒ báo agent trước khi làm bước 3.

**Bước 2 — Tạo chuỗi mới** (PowerShell trên máy bạn; giữ trong Notepad, không dán vào chat):
```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); ($b | ForEach-Object { $_.ToString('x2') }) -join ''
```

**Bước 3 — Đặt vào Cloud Run** (tạo revision mới, không gián đoạn):
```bash
gcloud run services update vitale-api --region asia-southeast1 --update-env-vars HEALTH_SNAPSHOT_SECRET=<chuỗi bước 2>
```
(Có thể gộp bước 0.4 vào cùng lệnh: thêm `--max-instances=1`.)

**Bước 4 — Đặt vào GitHub**: trang Repository secrets ở bước 1 → `HEALTH_SNAPSHOT_SECRET` → **Update** (chưa có thì **New repository secret**, Name đúng `HEALTH_SNAPSHOT_SECRET`) → dán chuỗi → Save.

**Bước 5 — Commit + push T0**, rồi Actions → **health-snapshot** (nếu đã Disable ở 0.2 thì bấm **Enable workflow**) → **Run workflow** → nhánh `main`.
- Xanh sau ~1 phút ⇒ xong; trang admin **Sức khoẻ hệ thống** có số liệu mới.
- Đỏ ⇒ mở job → bước `POST …` xem dòng cuối: `404` = URL sai (chưa push T0); `401` = 2 chuỗi không khớp (làm lại bước 3–4); `timed out` = backend khởi động quá 90 s, bấm chạy lại.
