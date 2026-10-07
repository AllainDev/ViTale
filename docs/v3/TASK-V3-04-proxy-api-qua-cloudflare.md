# TASK-V3-04 — Đưa API ra sau Cloudflare: proxy `vitale.com.vn/api/v1/*` (Pages Functions)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 |
| Phụ thuộc | V3-03 |
| Effort | H (2 commit: proxy + backend; đổi frontend) |
| Xử lý | E10, FINDINGS V3-001, V3-003 |
| Skill | `security-review`, `deployment-patterns` |
| ⚠ Chờ | Q-23 (staging), Q-24 (kiểu deploy Pages) — dùng mặc định trong `QUESTIONS.md`. Q-22: chủ dự án có quyền Cloudflare ✅ |

## 1. Mục tiêu (kiểm được)
```
Trình duyệt ─> vitale.com.vn (Cloudflare)
                ├─ /*          → Pages (static, như hiện tại)
                └─ /api/v1/*   → Pages Function ──[X-ViTale-Proxy: bí mật]──> Cloud Run (*.run.app)
```
1. Khách + admin chỉ dùng **một domain** ⇒ cookie host-only, không cần CORS.
2. Mọi request API qua Cloudflare (rate limit, chống bot gói Free). Gói Functions Free có trần request/ngày ⇒ bị tấn công thì **lỗi tạm thời, không mất tiền**.
3. Backend từ chối request không đến từ proxy (`PROXY_REQUIRED`) khi bật `REQUIRE_PROXY_SECRET`.
4. Chat SSE vẫn hiện chữ dần qua proxy; upload presigned R2 (đi thẳng R2) vẫn chạy.
5. Link QR (`vitale.com.vn/scan#t=`) không bị ảnh hưởng.

## 2. Hiện trạng
- Frontend gọi `API_BASE_URL` (`src/lib/apiBase.ts`) = `NEXT_PUBLIC_API_URL` (production `https://api.vitale.com.vn/api/v1`).
- `api.vitale.com.vn` = CNAME `ghs.googlehosted.com` (Cloud Run domain mapping), header `server: Google Frontend`, KHÔNG qua Cloudflare.
- Repo chưa có `functions/` cho Pages. `public/_headers` có sẵn (V31).
- Cookie: khách (refresh token) + nhân viên `vitale_staff` (Path `/api/v1/admin`, D2). Kiểm có đặt `Domain=` không.
- `ForwardedHeaders` + middleware IP Cloud Run (V3-03).

## 3. Phạm vi file
- TẠO `frontend/functions/api/v1/[[path]].ts` (đặt cạnh thư mục gốc Pages build — xác minh ở bước 0), `frontend/functions/__tests__/proxy.test.ts` (Jest, gọi hàm `onRequest` với `Request` giả)
- SỬA `backend/WebApi/Program.cs` (middleware `RequireProxySecret`, nguồn IP `X-Real-IP` khi secret hợp lệ), file cấu hình cookie nếu có `Domain=`, `.env.example`
- TẠO test `WebApi.IntegrationTests/ProxySecretTests.cs`
- SỬA `frontend/.env.example`; `src/lib/apiBase.ts` (cho phép giá trị tương đối `/api/v1`) + test
- TẠO `docs/v3/V3-04-HUONG-DAN-CLOUDFLARE.md`

## 4. Các bước
### Bước 0 — báo cáo (DỪNG chờ duyệt)
Cấu hình Pages hiện tại (root directory, build command, output dir) lấy từ chủ dự án hoặc dashboard; mọi chỗ set cookie (`grep -rn "Append(\|CookieOptions" backend --include=*.cs`); CORS hiện tại; CORS bucket R2. Kế hoạch 5 bước chuyển đổi (mục 5) điều chỉnh theo thực tế.

### Bước 1 — Proxy (`functions/api/v1/[[path]].ts`)
- URL đích = `env.API_ORIGIN` + đường dẫn gốc (GIỮ nguyên `/api/v1/...`) + query.
- Chuyển method, header, body **dạng stream** (`request.body`, không `await request.text()`), `redirect: 'manual'`.
- Bỏ header hop-by-hop (`connection`, `keep-alive`, `transfer-encoding`, `upgrade`, `proxy-*`) và `host`.
- Thêm: `X-ViTale-Proxy: env.PROXY_SECRET`, `X-Real-IP: CF-Connecting-IP`, `X-Country: CF-IPCountry`, `X-Request-Id` (giữ nếu có, không thì `crypto.randomUUID()`).
- Trả `new Response(upstream.body, { status, headers })` ⇒ SSE chảy qua. Giữ nguyên `Set-Cookie` (nhiều header).
- Lỗi mạng/timeout ⇒ `{ errorCode: "UPSTREAM_UNAVAILABLE" }` 502; KHÔNG để lộ URL `run.app`.
- Không cache (`Cache-Control` do backend quyết định).
- Thư mục `functions/` phải bị loại khỏi type-check của Next (`tsconfig.json` → `exclude`) để `npm run build` không vấp kiểu `PagesFunction`; dùng kiểu tự khai báo tối thiểu, không thêm package `@cloudflare/workers-types` trừ khi build bắt buộc.

### Bước 2 — Backend
- Middleware đầu pipeline: `REQUIRE_PROXY_SECRET=true` mà header `X-ViTale-Proxy` không khớp 1 trong `PROXY_SHARED_SECRETS` (so sánh `CryptographicOperations.FixedTimeEquals`) ⇒ 403 `PROXY_REQUIRED`. Ngoại lệ: `/health` (để Cloud Run/uptime check).
- Secret hợp lệ ⇒ IP khách = `X-Real-IP` (bỏ qua X-Forwarded-For).
- Cookie: KHÔNG đặt `Domain` (host-only) — có thì bỏ; giữ `Secure`, `HttpOnly`, `SameSite`.

### Bước 3 — Frontend
- `NEXT_PUBLIC_API_URL=/api/v1` ở production (env trên Pages). `apiBase.ts` chấp nhận giá trị tương đối. Dev: Next `rewrites` KHÔNG dùng được với `output: 'export'` ⇒ dev vẫn dùng `http://localhost:5000/api/v1` (giữ).

### Bước 4 — Hướng dẫn chủ dự án (viết vào `V3-04-HUONG-DAN-CLOUDFLARE.md`)
1. Pages → Settings → Environment variables (Production, mã hoá): `API_ORIGIN` = URL `https://<service>-<hash>.<region>.run.app`, `PROXY_SECRET` = chuỗi ngẫu nhiên 32 byte (lệnh tạo: `[Convert]::ToBase64String((1..32|%{Get-Random -Max 256}))` trong PowerShell).
2. Cloud Run: thêm `PROXY_SHARED_SECRETS` = cùng chuỗi, `REQUIRE_PROXY_SECRET=false` (bật sau).
3. Cloudflare → Security → WAF → Rate limiting rules (gói Free có 1 luật): `URI Path starts with /api/v1/auth/` ⇒ 10 request / 10 giây / IP ⇒ Block 10 giây (gói Free chỉ cho một số mức thời gian — chọn mức có sẵn).
4. Bot Fight Mode: CHỈ bật sau khi thử chat + đăng nhập vẫn chạy; chặn nhầm thì tắt.

## 5. Chuyển đổi không gián đoạn (mỗi bước chủ dự án deploy + xác nhận, agent dừng chờ)
1. Deploy proxy (frontend vẫn gọi `api.vitale.com.vn`) ⇒ `curl https://vitale.com.vn/api/v1/health` = 200.
2. Deploy backend (`REQUIRE_PROXY_SECRET=false`).
3. Đổi `NEXT_PUBLIC_API_URL=/api/v1` trên **Preview** trước ⇒ thử: đăng nhập khách (email, Google, Facebook), đăng nhập nhân viên + 2FA, quét `/scan#t=` mã KIỂM THỬ, chat (chữ hiện dần), upload model/ảnh R2, xuất ZIP QR ⇒ rồi mới đổi Production.
4. Bật `REQUIRE_PROXY_SECRET=true` ⇒ `curl https://<run.app>/api/v1/dolls` = 403.
5. Sau 7 ngày ổn: bỏ domain mapping `api.vitale.com.vn` + bản ghi DNS. (Google/Facebook OAuth: cập nhật redirect URI nếu đang trỏ `api.`.)
Rollback từng bước: đặt lại `NEXT_PUBLIC_API_URL` cũ / `REQUIRE_PROXY_SECRET=false`.

## 6. Test
- Proxy: giữ method/body/query; bỏ hop-by-hop; có header bí mật; lỗi upstream không lộ `run.app`; 2 `Set-Cookie` giữ đủ.
- Backend: thiếu secret + bật cờ ⇒ 403; secret thứ 2 (xoay vòng) ⇒ 200; `/health` luôn 200; rate limit đếm theo `X-Real-IP`.

## 7. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| build + test backend/frontend | PASS |
| `npx wrangler pages dev frontend/out --compatibility-date=2026-10-01` (nếu có wrangler) + gọi `/api/v1/health` | 200 qua proxy |

## 8. Commit
1. `feat(infra): V3-04 proxy /api/v1 qua Cloudflare Pages Functions + bắt buộc secret proxy`
2. `chore(frontend): V3-04 API_BASE tương đối /api/v1`
