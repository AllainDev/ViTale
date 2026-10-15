> Đã thay bằng docs/v4/TASK-V4-09 — site là Worker, không phải Pages.

# V3-04 — Hướng dẫn chuyển API ra sau Cloudflare (chủ dự án bấm tay)

```
Trình duyệt ─> vitale.com.vn (Cloudflare)
                ├─ /*          → Pages (static)
                └─ /api/v1/*   → Pages Function frontend/functions/api/v1/[[path]].ts ──[X-ViTale-Proxy]──> Cloud Run (*.run.app)
```

## 0. Hiện trạng đã kiểm trong repo (bước 0 — agent tự quyết)
- Pages: theo V31 §6.6 — root `frontend`, build `npm ci && npm run build`, output `out` ⇒ thư mục Functions phải là `frontend/functions/` (đã tạo). Pages tự nhận `functions/` cạnh thư mục root khi build từ Git. **Nếu bạn deploy tay (wrangler/kéo thả `out`) thì Functions KHÔNG được đưa lên** — báo agent.
- Cookie: `vitale_jwt`, `vitale_refresh_token`, `vitale_staff` đều **host-only** (không đặt `Domain`) ⇒ qua proxy tự thành cookie của `vitale.com.vn`. Riêng cookie khách ẩn danh `vitale_session` dùng `COOKIE_DOMAIN` (`.vitale.com.vn`) — vẫn hợp lệ cho cả `vitale.com.vn`, giữ nguyên.
- Đăng nhập Google/Facebook là luồng redirect phía server, callback mặc định `/signin-google`, `/signin-facebook` (nằm NGOÀI `/api/v1` ⇒ proxy không chuyển). Đã thêm cờ `OAUTH_CALLBACK_UNDER_API=true` ⇒ callback thành `/api/v1/auth/signin-google|signin-facebook`. Backend dùng `X-Forwarded-Host` từ proxy (chỉ khi secret hợp lệ) ⇒ `redirect_uri` = `https://vitale.com.vn/api/v1/auth/signin-…`.
- CORS: sau khi chuyển, frontend và API cùng origin ⇒ CORS không còn tác dụng; giữ `CORS_ORIGINS` như cũ trong giai đoạn chuyển. CORS bucket R2 (upload presigned đi thẳng R2) không đổi.

## 1. Tạo bí mật proxy
PowerShell:
```powershell
[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Maximum 256 }))
```
Giữ chuỗi này (không gửi cho ai, không dán vào chat).

## 2. Cloudflare Pages — biến môi trường (Production, chọn **Encrypt**)
Pages → project → Settings → Environment variables:
| Biến | Giá trị |
|---|---|
| `API_ORIGIN` | URL gốc Cloud Run, dạng `https://vitale-api-xxxxxxxx-as.a.run.app` (Cloud Run → service → URL ở đầu trang; **không** phải `api.vitale.com.vn`) |
| `PROXY_SECRET` | chuỗi ở bước 1 |
Đặt cả cho môi trường **Preview**.

## 3. Cloud Run — biến môi trường
```bash
gcloud run services update vitale-api --region asia-southeast1 \
  --update-env-vars PROXY_SHARED_SECRETS=<chuỗi bước 1>,REQUIRE_PROXY_SECRET=false
```
(Nếu đang để secret ở Secret Manager thì thêm `PROXY_SHARED_SECRETS` vào đó như các secret khác.)

## 4. Chuyển đổi không gián đoạn — mỗi bước kiểm xong mới làm bước sau
1. **Deploy code V3-04** (push `main` ⇒ Pages build; deploy backend Cloud Run). Frontend vẫn gọi `api.vitale.com.vn`.
   Kiểm: `curl -s https://vitale.com.vn/api/v1/health` ⇒ `{"status":"healthy"}` (đi qua proxy).
2. **OAuth**: Google Cloud Console → APIs & Services → Credentials → OAuth client → *Authorized redirect URIs* **thêm** `https://vitale.com.vn/api/v1/auth/signin-google` (giữ URI cũ). Facebook Developers → Facebook Login → Settings → *Valid OAuth Redirect URIs* thêm `https://vitale.com.vn/api/v1/auth/signin-facebook`.
   Rồi Cloud Run: `--update-env-vars OAUTH_CALLBACK_UNDER_API=true`. ⚠ Từ lúc này, nút đăng nhập Google ở frontend CŨ (gọi `api.vitale.com.vn`) sẽ tạo `redirect_uri=https://api.vitale.com.vn/api/v1/auth/signin-google` — thêm luôn URI này vào Google/Facebook để giai đoạn chuyển không lỗi.
3. **Preview trước**: Pages → Settings → Environment variables → **Preview**: `NEXT_PUBLIC_API_URL=/api/v1` ⇒ tạo bản preview (push một nhánh hoặc Retry deployment). Trên URL preview thử: đăng ký/đăng nhập email, Google, Facebook, đăng nhập nhân viên + 2FA, quét `/scan#t=` mã KIỂM THỬ, chat (chữ hiện dần), upload model/ảnh R2 trong admin, xuất ZIP QR.
   ⚠ Domain preview (`*.pages.dev`) khác `vitale.com.vn` ⇒ OAuth trên preview sẽ báo sai redirect URI — bỏ qua OAuth ở preview, thử OAuth ở bước 4.
4. **Production**: đổi `NEXT_PUBLIC_API_URL=/api/v1` cho Production ⇒ Retry deployment ⇒ thử lại toàn bộ danh sách bước 3 trên `vitale.com.vn` (kể cả Google/Facebook).
5. **Khoá cửa sau**: Cloud Run `--update-env-vars REQUIRE_PROXY_SECRET=true` ⇒ kiểm `curl -s -o /dev/null -w "%{http_code}" https://<run.app>/api/v1/collections` = `403` và `https://vitale.com.vn/api/v1/collections` = `200`.
6. **Sau 7 ngày ổn định**: Cloud Run → Manage custom domains → xoá mapping `api.vitale.com.vn`; Cloudflare DNS xoá CNAME `api`; xoá redirect URI cũ `api.vitale.com.vn/...` ở Google/Facebook.

**Rollback** từng bước: đặt lại `NEXT_PUBLIC_API_URL=https://api.vitale.com.vn/api/v1` + Retry deployment / `REQUIRE_PROXY_SECRET=false` / `OAUTH_CALLBACK_UNDER_API=false`.

## 5. Cloudflare — chống lạm dụng (gói Free)
- Security → WAF → **Rate limiting rules** → Create (Free có 1 luật): *URI Path starts with* `/api/v1/auth/` ⇒ 10 request / 10 giây / IP ⇒ Block (chọn thời lượng có sẵn, ví dụ 10 giây).
- **Bot Fight Mode**: chỉ bật sau khi bước 4 chạy ổn; nếu chat/đăng nhập bị chặn nhầm ⇒ tắt.
- Gói Functions Free có trần request/ngày ⇒ bị spam thì API lỗi tạm thời (không phát sinh tiền).

## 6. Xoay vòng bí mật (khi cần)
Cloud Run: `PROXY_SHARED_SECRETS=<cũ>,<mới>` ⇒ Pages: `PROXY_SECRET=<mới>` ⇒ Retry deployment ⇒ Cloud Run: `PROXY_SHARED_SECRETS=<mới>`.
