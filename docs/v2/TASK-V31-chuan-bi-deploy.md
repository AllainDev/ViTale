# TASK-V31 — Chuẩn bị deploy: Cloudflare Pages + Cloud Run + Neon + R2

| Mục | Giá trị |
|---|---|
| Giai đoạn | 6 (deploy) |
| Phụ thuộc | V30 |
| Effort | M |
| Nguồn | Rà soát trước deploy 2026-10-05 (Claude) |

## 0. Kiến trúc đã chốt
| Thành phần | Nơi chạy | Tên miền |
|---|---|---|
| Frontend (Next static export) | Cloudflare Pages | `vitale.com.vn` (+ `www`) |
| Backend .NET (image `backend/Dockerfile`, target `runtime`) | Google Cloud Run, vùng `asia-southeast1`, max instances = 1 | `api.vitale.com.vn` |
| Postgres 16 + PostGIS | Neon free, vùng Singapore | — |
| File (model .glb, ảnh, TTS) | Cloudflare R2 | `r2.vitale.com.vn` |

Lý do chọn: chạy được miễn phí, cả ba nơi đều ở Singapore, gần khách VN. Cloud SQL tốn tiền, máy ảo e2-micro miễn phí thì chỉ có ở vùng US và có 1 GB RAM.
Frontend và API dùng chung tên miền gốc `vitale.com.vn` ⇒ cookie là first-party, Safari/iOS không chặn.

## 1. Mục tiêu (kiểm được)
1. `npm run build` sinh `frontend/out/` (static export) và không còn route `ƒ` nào.
2. Tài khoản demo `dev@vitale.vn` CHỈ được seed khi chạy Development.
3. Mọi chỗ đọc `NEXT_PUBLIC_API_URL` đều chuẩn hoá đuôi `/api/v1` qua một hàm dùng chung.
4. Trên Cloud Run (có biến `K_SERVICE`), Serilog không ghi file.
5. Dọn file rác ở gốc repo và workflow Render không còn dùng.

## 2. Phạm vi file
- SỬA `frontend/next.config.ts`: thêm `output: 'export'`, `images: { unoptimized: true }`; bỏ `headers()` và `allowedDevOrigins` không cần thiết cho build (`allowedDevOrigins` giữ lại được, nó chỉ có tác dụng khi chạy dev).
- TẠO `frontend/public/_headers`: chép 4 security header hiện có, cộng thêm `Cache-Control` cho `/manifest.json`.
- Static export không cho route động khi không có `generateStaticParams`, nên đổi 3 route sang query:
  - `app/admin/dolls/[id]/page.tsx` → `app/admin/dolls/detail/page.tsx` (`?id=&tab=`)
  - `app/admin/dolls/[id]/print/page.tsx` → `app/admin/dolls/print/page.tsx` (`?id=&batch=`)
  - `app/admin/users/[id]/page.tsx` → `app/admin/users/detail/page.tsx` (`?id=`)
  - Sửa mọi link: `admin/dolls/page.tsx:42`, `admin/dolls/[id]/print/page.tsx:69`, `admin/models/page.tsx:175`, `admin/products/page.tsx:564`, cộng các link tới `/admin/users/${...}` (tìm bằng grep, xem bước 3). Trang dùng `useSearchParams` ⇒ phải bọc trong `<Suspense>`.
- SỬA `frontend/src/lib/api.ts`: export `API_BASE_URL` đã có ⇒ thay các bản tự viết bằng import từ đây: `context/ChatContext.tsx:14`, `components/CanvasWrapper.tsx:10` (hai chỗ này đang LỖI: không thêm `/api/v1`), `context/AuthContext.tsx`, `lib/adminApi.ts`, `lib/requestsApi.ts`, `components/dolls/dollsApi.ts`, `components/auth/{AuthScreen,ProfileScreen,GoogleLoginButton,FacebookLoginButton}.tsx`, `app/auth/{forgot-password,reset-password,verify-email}/page.tsx`.
- SỬA `frontend/src/lib/imageHosts.ts`: `*.vitale.app` → `*.vitale.com.vn`.
- SỬA `backend/Infrastructure/Persistence/DatabaseSeeder.cs:84`: `if (isDevelopment) await SeedDevUserAsync(db);` + sửa comment F-033. Kiểm `DemoAccountTests`: nếu test đó gọi seed với `isDevelopment=false` thì sửa thành `true` (giữ nguyên ý định test: tài khoản demo ở dev có búp bê) và thêm 1 test: seed với `false` ⇒ không có `dev@vitale.vn`.
- SỬA `backend/WebApi/Program.cs`: chỉ `.WriteTo.File(...)` khi `Environment.GetEnvironmentVariable("K_SERVICE")` rỗng.
- SỬA `.env.example`: `NEXT_PUBLIC_API_URL=https://api.vitale.com.vn/api/v1`, `COOKIE_DOMAIN=.vitale.com.vn`, `CORS_ORIGINS=https://vitale.com.vn,https://www.vitale.com.vn,http://localhost:3000`, `CLOUDFLARE_R2_PUBLIC_URL=https://r2.vitale.com.vn`; bỏ email cá nhân ở `SMTP_USERNAME`/`SMTP_FROM_EMAIL` (để placeholder).
- XOÁ: `ApplyFix.cs`, `apply_fix.js`, `merge.sql`, `.github/workflows/deploy-render.yml`.
- KHÔNG đụng `docker-compose.prod.yml` (giữ làm phương án VPS dự phòng).

## 3. Bước 0 — kiểm kê
```bash
grep -rn "admin/users/\${\|admin/dolls/\${" frontend/src --include=*.tsx --include=*.ts
grep -rn "NEXT_PUBLIC_API_URL" frontend/src --include=*.ts --include=*.tsx | grep -v __tests__
grep -rn "SeedAsync" backend --include=*.cs | grep -v /obj/
```

## 4. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `scripts/verify.ps1` | đạt, không hồi quy |
| `npm run lint` | 0 lỗi |
| `NEXT_PUBLIC_API_URL=https://api.vitale.com.vn npm run build` | PASS, có `out/admin/users/detail/index.html`, không có route `ƒ` |
| `grep -rn "process.env.NEXT_PUBLIC_API_URL" frontend/src` (trừ test) | chỉ còn `lib/api.ts` |
| `npx playwright test --project=chromium` | PASS (sửa spec nếu nó dùng URL `[id]` cũ) |
| `test -e ApplyFix.cs` | False |

## 5. Commit
`chore(deploy): V31 — static export cho Cloudflare Pages, chuẩn hoá API URL, demo chỉ seed ở dev, dọn file rác`

---

## 6. Việc của CHỦ DỰ ÁN (làm theo thứ tự, agent không làm được)

### 6.1 Tên miền (iNET → Cloudflare)
1. Cloudflare → Add site `vitale.com.vn` (gói Free) ⇒ nhận 2 nameserver.
2. iNET → quản lý tên miền → đổi nameserver sang 2 cái của Cloudflare. Chờ trạng thái Active (vài giờ).

### 6.2 Secret mới (KHÔNG dùng lại giá trị dev)
Sinh mới: `JWT_SECRET` (≥ 64 ký tự), `STAFF_SECRET_KEY` (32 byte base64), `ADMIN_BOOTSTRAP_PASSWORD` (≥ 12 ký tự).
**Giữ nguyên**: `DOLL_TOKEN_HMAC_SECRET` = đúng giá trị đã dùng khi sinh lô QR 01 (khác là toàn bộ thiệp đã in vô hiệu).
API key Groq/MiniMax mới, email + App Password mới của ViTale. Thu hồi key và App Password cũ (xong việc này là đóng V-003).

### 6.3 Database — Neon
1. Tạo project ở vùng `AWS Asia Pacific (Singapore)`, Postgres 16. Trong SQL Editor chạy: `CREATE EXTENSION IF NOT EXISTS postgis;`
2. Copy connection string dạng `postgresql://...?sslmode=require` ⇒ dùng làm `DB_CONNECTION_STRING` (Program.cs tự đổi URI sang định dạng Npgsql).

### 6.4 Backend — Cloud Run
1. Console: bật billing (bắt buộc có thẻ, kể cả khi dùng gói free) + **đặt Budget alert** (vd 5 USD). Bật API Cloud Run + Artifact Registry + Secret Manager.
2. Build và đẩy image: `gcloud run deploy vitale-api --source backend --region asia-southeast1` (hoặc build `backend/Dockerfile` target `runtime` rồi đẩy lên Artifact Registry).
3. Cấu hình: container port **5000**, min instances 0, **max instances 1** (bộ đếm rate limit nằm trong bộ nhớ), RAM 512 MiB–1 GiB, `ASPNETCORE_ENVIRONMENT=Production`.
4. Biến môi trường (secret đặt qua Secret Manager): `DB_CONNECTION_STRING, JWT_SECRET, STAFF_SECRET_KEY, DOLL_TOKEN_HMAC_SECRET, MINIMAX_API_KEY, MINIMAX_BASE_URL, MINIMAX_MODEL, SMTP_*, REQUESTS_NOTIFY_EMAIL, CLOUDFLARE_R2_*, R2_MODEL_MAX_BYTES, OAUTH_GOOGLE_*, AZURE_TTS_*` +
   `FRONTEND_URL=https://vitale.com.vn`, `COOKIE_DOMAIN=.vitale.com.vn`, `CORS_ORIGINS=https://vitale.com.vn,https://www.vitale.com.vn`, `STAFF_COOKIE_SAMESITE=Lax`.
5. **Lần chạy ĐẦU**: thêm `RUN_MIGRATIONS_ON_STARTUP=true` + `ADMIN_BOOTSTRAP_USERNAME/PASSWORD/EMAIL` ⇒ deploy ⇒ log có `Seed complete.` ⇒ **xoá** các biến này rồi deploy lại (từ đó trở đi, có migration mới thì bật lại 1 lần).
6. Domain: Cloud Run → Manage custom domains → `api.vitale.com.vn` ⇒ trong Cloudflare thêm CNAME `api` → `ghs.googlehosted.com`, **DNS only (mây xám)**. Nếu bật proxy cam thì Google không cấp được chứng chỉ và IP client bị sai. Nếu vùng không hỗ trợ domain mapping ⇒ báo lại để chọn cách khác.
7. Kiểm: `curl https://api.vitale.com.vn/health` ⇒ `"healthy"`.

### 6.5 IP client (QUAN TRỌNG: rate limit + 2 câu dùng thử theo IP)
Mặc định `TRUSTED_PROXIES` rỗng ⇒ app dùng IP TCP, mà trên Cloud Run đó là IP proxy của Google ⇒ mọi khách chung 1 IP.
Sau deploy: đăng nhập admin ⇒ `/admin/system/audit` xem cột IP của lần đăng nhập. Nếu IP không phải IP mạng nhà bạn ⇒ đặt `TRUSTED_PROXIES` = dải IP đó (vd `169.254.0.0/16`), deploy lại, kiểm lại cho tới khi audit hiện đúng IP thật.

### 6.6 Frontend — Cloudflare Pages
Connect GitHub repo (private được). Root `frontend`, build `npm ci && npm run build`, output `out`, biến môi trường: `NEXT_PUBLIC_API_URL=https://api.vitale.com.vn/api/v1`, `NEXT_PUBLIC_GOOGLE_CLIENT_ID`, `NODE_VERSION=22`. Custom domain `vitale.com.vn` + `www`.

### 6.7 R2
Custom domain bucket assets = `r2.vitale.com.vn`. CORS cho phép `https://vitale.com.vn` với PUT/GET. Lifecycle TTS chỉ áp prefix `tts/` (V08 mục 0).

### 6.8 OAuth & nhập dữ liệu
- Google Cloud Console → OAuth client: thêm origin `https://vitale.com.vn` và redirect URI `https://api.vitale.com.vn/api/v1/auth/...` (đúng đường dẫn callback hiện dùng ở dev, đổi host).
- Nhập lô QR 01 (`noi-bo/nhap-vao-db.sql`) vào Neon SAU khi seed xong (cần sản phẩm Nàng Tấm đã có).
- Đăng nhập admin ⇒ quét 2FA, đổi mật khẩu ⇒ tạo tài khoản Manager ⇒ upload `nangtam.glb`.

### 6.9 Kiểm tay sau deploy (trước khi bán)
Đăng ký + email xác minh tới · đăng nhập trên iPhone Safari · quét 1 thiệp thật ⇒ mở khoá ⇒ chat 3D trả lời · khách chưa đăng nhập hỏi câu thứ 3 bị chặn · gửi form Đặt hàng ⇒ email tới hộp ViTale · admin upload model.

### 6.10 Backup
Neon free có khôi phục theo thời điểm trong 24 h (6 h với một số gói). Mỗi tuần chạy `pg_dump` thêm một bản về máy / lên R2 bucket `vitale-backups`.
