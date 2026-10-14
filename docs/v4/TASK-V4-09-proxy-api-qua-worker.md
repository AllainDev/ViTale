# TASK-V4-09 — Proxy `vitale.com.vn/api/v1/*` bằng chính Worker `vitale` (làm lại V3-04 cho đúng kiểu Worker)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V4-08 (cookie `Lax`), V4-00 (workflow sức khoẻ) |
| Effort | M (code nhỏ, nhiều bước tay có kiểm) |
| Xử lý | S7, N1 (phần còn lại) |
| Skill | `deployment-patterns`, `security-review`, `react-testing` |

## 1. Mục tiêu (kiểm được)
1. `curl -s https://vitale.com.vn/api/v1/health` ⇒ `{"status":"healthy"}` (đi qua Worker tới Cloud Run).
2. Request tới file tĩnh **không** chạy code Worker (không tính vào ~100.000 request/ngày); chỉ `/api/*` chạy Worker.
3. Chat qua proxy: chữ hiện dần (SSE không bị gom).
4. Trang Sức khoẻ ô "Proxy Cloudflare" đọc số request của Worker `vitale`.
5. Sau các bước tay: FE gọi `/api/v1` cùng tên miền; Cloud Run từ chối request không qua proxy (`403`).

## 2. Hiện trạng (đã xác minh)
- `frontend/functions/api/v1/[[path]].ts` (hàm `onRequest({ request, env })`, `env.API_ORIGIN`, `env.PROXY_SECRET`) + `frontend/functions/__tests__/proxy.test.ts` (`@jest-environment node`) — viết theo kiểu **Pages Functions**.
- Site là **Worker static assets**: deploy `npx wrangler deploy --assets=out --name vitale --compatibility-date=2026-10-05` ⇒ chỉ thư mục `out` được đưa lên, `functions/` bị bỏ qua ⇒ `vitale.com.vn/api/v1/*` = 404 (kiểm 14/10). Chưa có `wrangler.jsonc`/`wrangler.toml`; `wrangler` không nằm trong `package.json` (Workers Builds tự chạy `npx wrangler`).
- `frontend/tsconfig.json` `exclude: ["node_modules", "functions"]`.
- `frontend/public/_headers` có khối `https://:project.pages.dev/*` (chỉ có tác dụng với Pages).
- Backend sẵn sàng (V3-04): `PROXY_SHARED_SECRETS`, `REQUIRE_PROXY_SECRET`, `OAUTH_CALLBACK_UNDER_API` (`Program.cs` ~dòng 479, 625). `COOKIE_DOMAIN` mẫu `.vitale.com.vn`.
- `backend/Infrastructure/Services/Health/ExternalProbes.cs` `CloudflareProbe` (~dòng 175–215) đọc `pagesFunctionsInvocationsAdaptiveGroups` (Pages) ⇒ với Worker luôn 0.
- Tài liệu Cloudflare (đã đọc 15/10): `assets.run_worker_first` nhận **mảng mẫu đường dẫn** (`*`, phủ định `!`) ⇒ chỉ các đường dẫn đó chạy Worker trước; đường dẫn khác: có file tĩnh ⇒ trả file, không có ⇒ chuyển vào Worker (Worker gọi `env.ASSETS.fetch` ⇒ áp `not_found_handling` như hiện tại).

## 3. Phạm vi file
**Commit 1**: DI CHUYỂN `frontend/functions/api/v1/[[path]].ts` ⇒ `frontend/worker/proxy.ts` (bằng `git mv`, giữ nội dung, chỉ sửa chú thích đầu file); DI CHUYỂN `frontend/functions/__tests__/proxy.test.ts` ⇒ `frontend/worker/__tests__/proxy.test.ts` (sửa đường import + tên `describe`); TẠO `frontend/worker/index.ts`; TẠO `frontend/wrangler.jsonc`; `frontend/tsconfig.json`; `frontend/public/_headers`; `backend/Infrastructure/Services/Health/ExternalProbes.cs` (+ test probe nếu có); `docs/v3/V3-04-HUONG-DAN-CLOUDFLARE.md` (**chỉ thêm** 1 dòng đầu file: "Đã thay bằng docs/v4/TASK-V4-09 — site là Worker, không phải Pages."); `docs/v4/PROGRESS.md`.
**Commit 2** (chỉ khi chủ dự án báo xong bước tay 5): `.github/workflows/health-snapshot.yml` (URL).

## 4. Các bước
### Commit 1
1. `frontend/worker/index.ts`:
   ```ts
   import { onRequest, type ProxyEnv } from './proxy';

   interface Env extends ProxyEnv { ASSETS: { fetch(req: Request): Promise<Response> } }

   export default {
     fetch(request: Request, env: Env): Promise<Response> {
       const { pathname } = new URL(request.url);
       if (pathname === '/api/v1' || pathname.startsWith('/api/v1/')) return onRequest({ request, env });
       return env.ASSETS.fetch(request);
     },
   };
   ```
   (Không thêm `@cloudflare/workers-types`; kiểu tự khai báo như file cũ.)
2. `frontend/wrangler.jsonc` — chỉ chuyển đúng các cờ đang dùng sang file, thêm Worker:
   ```jsonc
   {
     // V4-09: Worker `vitale` = file tĩnh (out/) + proxy /api/* tới Cloud Run.
     // Biến runtime API_ORIGIN, PROXY_SECRET đặt ở Dashboard (kiểu Secret), KHÔNG ghi ở đây.
     "name": "vitale",
     "main": "worker/index.ts",
     "compatibility_date": "2026-10-05",
     "keep_vars": true,
     "assets": {
       "directory": "./out",
       "binding": "ASSETS",
       "run_worker_first": ["/api/*"]
     }
   }
   ```
   Không thêm `not_found_handling`/`html_handling` (giữ mặc định như hiện tại). Không thêm `routes` (tên miền đã gắn ở Dashboard).
3. Kiểm cục bộ: trong `frontend`: `npm run build` rồi `npx --yes wrangler@4 deploy --dry-run --outdir ../.wrangler-dry` ⇒ không lỗi, có bundle. Xoá thư mục dry-run sau khi kiểm (không commit). Có lỗi phiên bản/khoá cấu hình ⇒ DỪNG, ghi FINDINGS, báo nguyên văn lỗi.
4. `tsconfig.json`: `"exclude": ["node_modules", "worker"]` (thay `functions`). Thư mục `functions/` phải **không còn** sau `git mv`.
5. `_headers`: xoá 2 dòng `# V3-17: bản xem trước Cloudflare Pages…` và khối `https://:project.pages.dev/*` + `X-Robots-Tag`.
6. `CloudflareProbe`: đổi truy vấn sang Workers, lọc đúng script `vitale`, từ 00:00 UTC hôm nay (hạn mức Workers Free tính theo ngày UTC):
   ```graphql
   query($a:String!,$t:Time!,$s:String!){viewer{accounts(filter:{accountTag:$a}){workersInvocationsAdaptive(limit:1000,filter:{datetime_geq:$t,scriptName:$s}){sum{requests errors}}}}}
   ```
   biến `t = DateTime.UtcNow.Date.ToString("yyyy-MM-ddTHH:mm:ssZ")`, `s = "vitale"`; đọc mảng `workersInvocationsAdaptive`. Sửa chú thích lớp và chuỗi hiển thị: "request Worker /api hôm nay". Phần đo 502/504 theo zone giữ nguyên. **Không** biết chắc tên trường GraphQL trước khi chạy thật ⇒ trong báo cáo ghi "[CHƯA KIỂM THẬT]"; chủ dự án kiểm ở bước tay 7.
7. Test: `proxy.test.ts` chạy nguyên như cũ (chỉ đổi đường import). Thêm `frontend/worker/__tests__/index.test.ts` (`@jest-environment node`): `/api/v1/collections` ⇒ gọi `fetch` tới `API_ORIGIN` (mock); `/vi/` và `/api-docs` ⇒ gọi `env.ASSETS.fetch` (mock), không gọi `fetch`.

### Commit 2 (DỪNG chờ chủ dự án báo xong bước tay 5)
8. `health-snapshot.yml`: URL ⇒ `https://vitale.com.vn/api/v1/internal/health/snapshot`; sửa chú thích tương ứng (ASCII).

## 5. Test
| Lệnh | Mong đợi |
|---|---|
| `npm test -- worker` (trong `frontend`) | PASS |
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~Health"` | PASS |
| `scripts/verify.ps1` | PASS |

## 6. Kiểm chứng (sau từng bước tay ở mục 7)
| Kiểm | Mong đợi |
|---|---|
| `curl -s https://vitale.com.vn/api/v1/health` | `{"status":"healthy"}` |
| `curl -sI https://vitale.com.vn/vi/` | 200, có `x-frame-options: DENY` (từ `_headers`) |
| `curl -sN https://vitale.com.vn/api/v1/chat/accessory/nonBaTam?language=vi \| head -c 300` | Nhiều dòng `event: content` về dần |
| Cloudflare → Workers → `vitale` → Metrics, sau khi mở vài trang | Số request chỉ tăng khi gọi `/api/*` |

## 7. Việc chủ dự án làm tay (theo đúng thứ tự, mỗi bước kiểm xong mới làm bước sau)
0. **Chuẩn bị bí mật proxy**: tạo chuỗi ngẫu nhiên bằng lệnh PowerShell ở `00-KIEM-KE` mục G bước 2. Cloud Run: `gcloud run services update vitale-api --region asia-southeast1 --update-env-vars PROXY_SHARED_SECRETS=<chuỗi>` (chưa bật `REQUIRE_PROXY_SECRET`). Kiểm `COOKIE_DOMAIN`: `gcloud run services describe vitale-api --region asia-southeast1 --format=yaml | grep -A1 "name: COOKIE_DOMAIN"` ⇒ phải **không có** hoặc là `.vitale.com.vn` / `vitale.com.vn`. Là `api.vitale.com.vn` ⇒ DỪNG, báo agent (cookie khách sẽ hỏng sau bước 4).
1. **Biến runtime của Worker**: Cloudflare → Workers & Pages → `vitale` → **Settings → Variables and Secrets** (phần runtime, **không phải** ô Variables trong Build) → Add → Type **Secret**: `API_ORIGIN` = URL `https://vitale-api-….run.app` (lấy ở Cloud Run, **không** có `/api/v1`, không dấu `/` cuối); `PROXY_SECRET` = chuỗi bước 0.
2. **Đổi lệnh deploy**: Settings → Build → **Deploy command** ⇒ `npx wrangler deploy`. Push commit 1 ⇒ build tự chạy. Kiểm 4 dòng bảng mục 6.
3. **OAuth**: làm đúng bước 2 của `docs/v3/V3-04-HUONG-DAN-CLOUDFLARE.md` §4 (thêm redirect URI `https://vitale.com.vn/api/v1/auth/signin-google` và `…/signin-facebook`, giữ URI cũ; rồi `OAUTH_CALLBACK_UNDER_API=true`).
4. **Chuyển FE sang proxy**: Settings → Build → Variables (biến **Build**) ⇒ `NEXT_PUBLIC_API_URL=/api/v1` ⇒ Retry build. Thử trên `vitale.com.vn`: đăng ký/đăng nhập email, Google, Facebook, đăng nhập nhân viên + 2FA, quét `/scan#t=` mã KIỂM THỬ, chat (chữ hiện dần + giọng), upload ảnh/model trong admin, xuất ZIP QR. Người đang đăng nhập sẽ bị **đăng xuất 1 lần** (cookie cũ thuộc `api.vitale.com.vn`). Hỏng ⇒ đặt lại `NEXT_PUBLIC_API_URL=https://api.vitale.com.vn/api/v1` + Retry.
5. **Khoá cửa sau**: `--update-env-vars REQUIRE_PROXY_SECRET=true` ⇒ `curl -s -o /dev/null -w "%{http_code}" https://<run.app>/api/v1/collections` = `403`; `https://vitale.com.vn/api/v1/collections` = `200`. Báo agent làm **commit 2**, push, rồi Actions → health-snapshot → Run workflow ⇒ xanh. (Từ lúc này tới khi push commit 2, workflow gọi `api.vitale.com.vn` sẽ đỏ — làm liền tay.)
6. **Sau 7 ngày ổn định**: bước 6 của V3-04 §4 (gỡ `api.vitale.com.vn` ở Cloud Run + DNS + redirect URI cũ).
7. Trang admin Sức khoẻ ⇒ ô "Proxy Cloudflare" có số > 0 sau khi có người dùng. Báo lỗi GraphQL (nếu ô đỏ/xám kèm thông báo) cho agent.
8. Tab **Domains & Routes** của `vitale`: nếu route `vitale.<tài khoản>.workers.dev` đang bật ⇒ tắt (tránh Google lập chỉ mục bản trùng, và V4-08 đã làm đăng nhập ở đó không chạy).

Rollback: bước 2 ⇒ đặt Deploy command lại như cũ `npx wrangler deploy --assets=out --name vitale --compatibility-date=2026-10-05` (khi đó `wrangler.jsonc` vẫn bị đọc ⇒ nếu lỗi, revert commit 1); bước 4 ⇒ đặt lại `NEXT_PUBLIC_API_URL`; bước 5 ⇒ `REQUIRE_PROXY_SECRET=false`; bước 3 ⇒ `OAUTH_CALLBACK_UNDER_API=false`.

## 8. Commit
1. `fix(infra): V4-09 proxy /api/v1 bằng Worker vitale (thay Pages Functions không chạy)`
2. `ci(health): V4-09 workflow sức khoẻ gọi qua vitale.com.vn`
