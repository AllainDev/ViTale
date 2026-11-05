# Hướng dẫn chủ dự án: đưa đợt V4 lên production — từng bước

> 05/11/2026: backend nay tự deploy khi push `main` (GitHub Actions) — xem `HUONG-DAN-TU-DEPLOY-BACKEND.md`. Các lệnh `gcloud run deploy` tay ở dưới chỉ còn để tham khảo / dự phòng.

Bản 17/10/2026. Code V4 đã xong và đã kiểm:
- backend 699 test, frontend 562 test, Playwright 55 test giao diện: tất cả PASS;
- 3 test e2e cũ fail, nhưng đã fail từ trước V4 (xem FINDINGS V4-012);
- 6 migration đã diễn tập trên DB dev.

Code đang nằm **trên máy này, chưa push**: `main` đi trước GitHub hơn 40 commit. Production vẫn chạy bản 14/10.

**Ký hiệu**
- 🧑 **Bạn làm**: bấm dashboard, nhập bí mật, thử trên điện thoại.
- 🤖 **Tôi làm được**: bạn chỉ cần nhắn đúng câu trong ngoặc «…».
- ✅ **Kết quả đúng**: thấy thế này mới làm bước sau. Thấy khác thì dừng, nhắn tôi.

**Nguyên tắc an toàn**
- Bí mật (chuỗi ngẫu nhiên, mật khẩu, key PayPal / SePay) **chỉ bạn gõ**, không dán vào chat với tôi. Mọi thứ tôi đọc đều đi qua máy chủ AI.
- Lệnh `gcloud` **không chứa bí mật** thì tôi chạy giúp được. Máy này đã đăng nhập Google Cloud project `vitale-prod-510701`.
- Nên làm vào giờ ít khách (tối muộn). Phần 2 làm liền một mạch, khoảng 40 phút.

---

## Phần 0 — Việc tôi đã kiểm / đã sửa sẵn (bạn không cần làm)

Tôi đã đọc cấu hình Cloud Run `vitale-api`. Chỉ đọc tên biến, không đọc giá trị bí mật.

| Mục | Hiện trạng | Cần làm? |
|---|---|---|
| `max-instances` | 1 | Không |
| `CHAT_MEMBER_DAILY_LIMIT` / `CHAT_PREMIUM_DAILY_LIMIT` | chưa đặt ⇒ code mới mặc định **3** / **50** câu mỗi ngày | Không |
| `TTS_*`, `EMAIL_PER_RECIPIENT_DAILY` | chưa đặt ⇒ mặc định 20.000 / 300.000 ký tự, 3 thư | Không |
| IP khách (rate limit) | code tự lấy từ `X-Forwarded-For` của Cloud Run | Không |
| **`HEALTH_SNAPSHOT_SECRET`** | **CHƯA ĐẶT** ⇒ việc đo sức khoẻ luôn bị từ chối. Từ V4, việc **dọn dữ liệu** (log lỗi, khách rác, chat / GPS quá 12 tháng) chỉ chạy kèm lần đo này | **Bắt buộc** — bước 1.3 → 1.5 |
| Biến proxy (`PROXY_SHARED_SECRETS`…) | chưa có | Bước 1.4 và Phần 3 |
| `CF_ANALYTICS_TOKEN`… (ô "Proxy Cloudflare" trên trang Sức khoẻ) | chưa có ⇒ ô hiện "chưa đo" | Không bắt buộc — xem 3.5 |

**Đã sửa (commit `4ca5dca`)**
- Lệnh deploy cũ `gcloud run deploy --source backend` tải lên 2.434 file, gồm cả thư mục build và `appsettings.Development.json`. File này chứa bí mật dev và từng bị đóng vào image production.
- Nay chỉ còn 461 file, không có file đó. Đã thêm `backend/.gcloudignore` và 1 dòng trong `backend/.dockerignore`.
- 13 lần deploy trước vẫn để lại file zip nguồn trong kho riêng của project: bucket `run-sources-vitale-prod-510701-asia-southeast1`, không công khai. Xoá không bắt buộc, xem Phần 6.

---

## Phần 1 — Chuẩn bị (khoảng 30 phút, web đang chạy không bị ảnh hưởng)

### 1.1 🧑 Sao lưu database (Neon)
1. Vào **console.neon.tech**, mở project ViTale.
2. Menu trái → **Branches** → **New branch**.
3. Đặt:
   - Tên: `truoc-v4-1710`
   - Parent: `main`
   - Dữ liệu: **Current point in time** (Head)

   Bấm **Create**.
4. ✅ Danh sách Branches có thêm `truoc-v4-1710`.

Đây là điểm quay lại nếu dữ liệu có vấn đề.

### 1.2 🧑 Kiểm email trùng (V4-23)
1. Neon → **SQL Editor**. Góc trên chọn branch `main` và database của ViTale.
2. Dán câu sau, bấm **Run**:
   ```sql
   select count(*) as so_nhom_trung
   from (select lower(trim(email)) from passport_accounts group by 1 having count(*) > 1) t;
   ```
3. ✅ Ra `0` ⇒ làm tiếp.
4. Khác `0` ⇒ **dừng**, nhắn tôi **con số** (không gửi email). Tôi viết câu xử lý trước khi deploy.

### 1.3 🧑 Tạo 2 chuỗi bí mật
Mở **PowerShell** trên máy này. Chạy lệnh dưới **2 lần**, mỗi lần ra 1 chuỗi 64 ký tự:
```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); ($b | ForEach-Object { $_.ToString('x2') }) -join ''
```
- **Chuỗi A** — đo sức khoẻ (`HEALTH_SNAPSHOT_SECRET`): dùng ở Cloud Run **và** GitHub.
- **Chuỗi B** — proxy: `PROXY_SHARED_SECRETS` ở Cloud Run **và** `PROXY_SECRET` ở Cloudflare. Hai chỗ phải giống hệt nhau.

Cất 2 chuỗi vào trình quản lý mật khẩu hoặc Notepad. Không gửi cho ai, không dán vào chat.

### 1.4 🧑 Đặt 2 bí mật lên Cloud Run
Lệnh này có bí mật nên bạn tự chạy. Nó tạo bản chạy mới của **code cũ**, web không gián đoạn.

Trong PowerShell (thay `<A>` và `<B>`):
```powershell
gcloud run services update vitale-api --region asia-southeast1 --update-env-vars "HEALTH_SNAPSHOT_SECRET=<A>,PROXY_SHARED_SECRETS=<B>"
```
- ✅ Dòng cuối có dạng `Service [vitale-api] revision [vitale-api-000NN-xxx] has been deployed and is serving 100 percent of traffic.`
- 🤖 Nhắn «kiểm 1.4». Tôi đọc lại cấu hình (chỉ tên biến) và ghi lại tên bản này, để quay lại nếu cần.

### 1.5 🧑 Đặt bí mật đo sức khoẻ lên GitHub
1. **github.com/AllainDev/ViTale** → **Settings** (của repo) → **Secrets and variables** → **Actions** → tab **Secrets**.
2. Đã có `HEALTH_SNAPSHOT_SECRET` ⇒ bấm **Update**. Chưa có ⇒ bấm **New repository secret**, Name gõ đúng `HEALTH_SNAPSHOT_SECRET`.
3. Value: dán **chuỗi A**. Bấm **Save**.
4. ✅ Danh sách có `HEALTH_SNAPSHOT_SECRET`, cập nhật vừa xong.

### 1.6 🧑 Đặt bí mật cho Worker Cloudflare (proxy `/api`)
1. **dash.cloudflare.com** → **Workers & Pages** → `vitale`.
2. **Settings** → **Variables and Secrets**. Đây là phần **runtime**, không phải ô Variables trong mục Build.
3. **Add**, Type **Secret**:
   - Name `API_ORIGIN`, Value `https://vitale-api-xvnokt7hza-as.a.run.app`. Gõ đúng từng ký tự: không có `/api/v1`, không có `/` ở cuối.
   - Name `PROXY_SECRET`, Value **chuỗi B**.
4. Bấm **Deploy** hoặc **Save** nếu được hỏi.
5. ✅ Có 2 dòng `API_ORIGIN`, `PROXY_SECRET`, kiểu Secret.

Nếu Cloudflare không cho thêm (Worker hiện chỉ có file tĩnh): bỏ qua, làm lại ngay sau bước 2.2. Khách không bị ảnh hưởng vì web chưa dùng đường `/api` của `vitale.com.vn`.

---

## Phần 2 — Đưa code lên (làm liền một mạch, khoảng 40 phút)

### 2.1 🧑 Đổi lệnh deploy frontend (V4-09)
1. Cloudflare → `vitale` → **Settings** → **Build**.
2. Ô **Deploy command**: xoá lệnh cũ `npx wrangler deploy --assets=out --name vitale --compatibility-date=2026-10-05`, thay bằng:
   ```
   npx wrangler deploy
   ```
   Code mới có `frontend/wrangler.jsonc` chứa đủ cấu hình.
3. Bấm **Save**. **Không** bấm Retry build — bước 2.2 sẽ tự build.

### 2.2 🤖 Push code lên GitHub
1. Nhắn «push đi». Tôi chạy `git push origin main`. Hoặc bạn tự chạy lệnh đó trong `C:\Users\Admin\Desktop\ViTale`.
2. 🧑 Cloudflare tự build. Vào `vitale` → **Deployments**, chờ bản mới nhất **Success** (3–6 phút).

Nếu build **Failed**: web vẫn chạy bản cũ, không ai bị ảnh hưởng. Mở build đó, chép khoảng 30 dòng cuối của log gửi tôi (log build không chứa bí mật). Tôi sửa rồi push lại.

### 2.3 🤖 Kiểm frontend mới
Nhắn «kiểm 2.3». Tôi chạy các lệnh chỉ đọc:
- `https://vitale.com.vn/vi` ⇒ 200, có `permissions-policy`.
- `https://vitale.com.vn/models/nangtam.v2.glb` ⇒ 200, `cache-control: public, max-age=2592000`.
- `https://vitale.com.vn/api/v1/health` ⇒ `{"status":"healthy"}`. Nghĩa là proxy đã chạy, dù web chưa dùng nó.

Lúc này frontend mới đang nói chuyện với backend cũ. Vẫn chạy được, nhưng làm tiếp 2.4 ngay.

### 2.4 🤖 Deploy backend + chạy 5 migration
Nhắn «deploy BE đi». Tôi chạy trong thư mục repo (lệnh không chứa bí mật):
```powershell
gcloud run deploy vitale-api --source backend --region asia-southeast1 --quiet --update-env-vars "RUN_MIGRATIONS_ON_STARTUP=true,HEALTH_CLOUD_RUN_MEMORY_GIB=1,HEALTH_CLOUD_RUN_MAX_INSTANCES=1"
```
- Mất khoảng 5–10 phút: Google build image, khởi động bản mới.
- Bản mới tự áp 5 migration: `AddTtsChars`, `AddEmailSendLog`, `AddPayments`, `NormalizeAccountEmails`, `HashAccountTokens`.
- 2 biến `HEALTH_CLOUD_RUN_*` chỉ để trang Sức khoẻ tính đúng máy 1 GiB / tối đa 1 bản.
- ✅ Dòng cuối: `... has been deployed and is serving 100 percent of traffic`.

Nếu migration lỗi: bản mới không khởi động được, **bản cũ vẫn chạy**, khách không bị ảnh hưởng. Tôi đọc log bằng `gcloud run services logs read vitale-api --region asia-southeast1 --limit 80`, tìm nguyên nhân và báo bạn.

Xong thì tôi tắt chế độ tự migrate (không bí mật):
```powershell
gcloud run services update vitale-api --region asia-southeast1 --remove-env-vars RUN_MIGRATIONS_ON_STARTUP
```
✅ Log bản mới có dòng `Database schema is up to date`.

### 2.5 🤖 Kiểm backend mới
Nhắn «kiểm 2.5». Tôi kiểm:
- `/health` ⇒ healthy.
- `/collections` ⇒ không còn `set-cookie`, có `strict-transport-security: max-age=86400`, nén `br`.
- `POST /chat/tts` khi chưa đăng nhập ⇒ `401`.
- `/chat/quota` có `premiumLimit: 30`.

### 2.6 🧑 Chạy đo sức khoẻ lần đầu (bật dọn dữ liệu)
1. GitHub → tab **Actions** → cột trái **health-snapshot**. Thấy nút **Enable workflow** thì bấm.
2. **Run workflow** → nhánh `main` → **Run workflow**.
3. ✅ Khoảng 1 phút sau có dấu tích xanh.
4. Nếu đỏ, mở job, xem dòng cuối:
   - `401`: chuỗi A ở GitHub và Cloud Run khác nhau ⇒ làm lại 1.4 + 1.5 với cùng 1 chuỗi.
   - `404`: backend mới chưa lên ⇒ xem lại 2.4.
   - `timed out`: backend khởi động chậm ⇒ chạy lại.
5. Admin → **Hệ thống → Sức khoẻ** (`/admin/system/health`). ✅ Có số đo mới, ô **Job nền** màu xanh. Các ô Neon / Cloudflare… hiện "chưa đo" là bình thường (xem 3.5).

### 2.7 🧑 Thử tay nhanh (15–20 phút, điện thoại + máy tính)
Dùng 1 email thử **mới** (ví dụ email phụ). Ghi lại dòng nào sai và bạn thấy gì.

| # | Làm | Mong đợi |
|---|---|---|
| 1 | Mở `vitale.com.vn`, đổi EN/VI | Trang lên, thấy Nàng Tấm 3D |
| 2 | Chưa đăng nhập: bấm 3 câu hỏi mẫu; chạm 2 chấm vàng (nón, áo) | Có trả lời **và có giọng đọc** |
| 3 | Chưa đăng nhập: gõ 1 câu vào ô chat, Enter ⇒ đăng nhập ⇒ quay lại | Thấy thẻ **Câu hỏi của bạn** + nút **Hỏi Nàng Tấm**. Bấm ⇒ có giọng. Thử cả iPhone Safari |
| 4 | Đăng ký bằng email thử | Nhận thư xác minh; bấm link ⇒ xác minh thành công |
| 5 | Đăng xuất ⇒ **Quên mật khẩu** ⇒ thư ⇒ đặt mật khẩu mới | Đăng nhập được bằng mật khẩu mới |
| 6 | Đăng nhập sai mật khẩu; đăng ký bằng mật khẩu yếu | Câu báo lỗi rõ, đúng ngôn ngữ đang chọn |
| 7 | Đăng nhập ⇒ hỏi 1 câu | Hiện `1 / 3 câu hôm nay` |
| 8 | Đăng nhập Google; đăng nhập Facebook | Vào được |
| 9 | Đang đăng nhập: F5; để yên 20 phút rồi bấm tiếp | Vẫn đăng nhập |
| 10 | Điện thoại: quét QR (camera), ghi âm câu hỏi (micro), check-in (GPS) | Trình duyệt hỏi quyền như cũ và chạy |
| 11 | Gửi 1 phiếu ở trang Liên hệ | Thư xác nhận tới, **không** chứa tên bạn tự gõ |
| 12 | Admin → **Người dùng** → mở email thử → **Xoá** (xoá mềm) → bấm nút mới hiện **Ẩn danh vĩnh viễn** → gõ `XOA VINH VIEN` → xác nhận | Báo "Đã ẩn danh tài khoản."; email thành `deleted-…@anonymized.invalid` |

Gửi tôi kết quả, ví dụ «2.7 ok hết» hoặc «2.7 dòng 3 sai: …».

---

## Phần 3 — Chuyển API về cùng tên miền `vitale.com.vn` (V4-09)

Làm sau Phần 2, cùng ngày hoặc hôm sau, khoảng 30 phút. Phải xong trước khi bật thanh toán (Phần 4) vì webhook PayPal / SePay gọi qua `vitale.com.vn`.

### 3.1 🧑 + 🤖 OAuth Google / Facebook
1. **Google Cloud Console** → **APIs & Services** → **Credentials** → OAuth client (loại Web) → **Authorized redirect URIs**. **Thêm** 2 dòng, giữ dòng cũ:
   - `https://vitale.com.vn/api/v1/auth/signin-google`
   - `https://api.vitale.com.vn/api/v1/auth/signin-google`

   Bấm **Save**.
2. **developers.facebook.com** → app ViTale → **Facebook Login** → **Settings** → **Valid OAuth Redirect URIs**. **Thêm**:
   - `https://vitale.com.vn/api/v1/auth/signin-facebook`
   - `https://api.vitale.com.vn/api/v1/auth/signin-facebook`

   Bấm **Save changes**.
3. 🤖 Nhắn «bật OAuth dưới api». Tôi chạy `gcloud run services update vitale-api --region asia-southeast1 --update-env-vars OAUTH_CALLBACK_UNDER_API=true`.
4. 🧑 Thử lại đăng nhập Google và Facebook. ✅ Vẫn vào được.

### 3.2 🧑 Cho frontend gọi API qua `vitale.com.vn/api/v1`
1. Cloudflare → `vitale` → **Settings** → **Build** → **Variables** (biến **Build**). Sửa `NEXT_PUBLIC_API_URL` thành:
   ```
   /api/v1
   ```
2. **Save** → **Deployments** → **Retry build** (hoặc nhắn tôi push 1 commit trống). Chờ **Success**.
3. Người đang đăng nhập (kể cả nhân viên) sẽ bị **đăng xuất 1 lần**, vì cookie cũ thuộc `api.vitale.com.vn`. Bình thường.
4. 🧑 Thử lại trên `vitale.com.vn`:
   - đăng nhập email, Google, Facebook;
   - đăng nhập nhân viên + 2FA;
   - quét QR 1 búp bê của bạn;
   - chat: chữ hiện dần, có giọng;
   - admin: upload ảnh / model, xuất ZIP QR.
5. 🤖 Nhắn «kiểm 3.2». Tôi kiểm proxy và kiểm chữ chat chảy dần qua proxy.
6. Có chức năng hỏng: đặt lại `NEXT_PUBLIC_API_URL=https://api.vitale.com.vn/api/v1`, **Retry build**, rồi nhắn tôi.

### 3.3 🤖 Đổi địa chỉ workflow đo sức khoẻ (V4-09 commit 2)
- Nhắn «làm V4-09 commit 2». Tôi sửa URL sang `https://vitale.com.vn/api/v1/internal/health/snapshot`, commit, push.
- 🧑 Actions → health-snapshot → **Run workflow**. ✅ Xanh.
- Bước này làm **trước** 3.4, ngược với thứ tự trong TASK-V4-09, để không có lúc workflow bị chặn và báo đỏ.

### 3.4 🤖 Khoá cửa sau (chỉ cho vào qua `vitale.com.vn`)
Nhắn «khoá cửa sau». Tôi chạy `gcloud run services update vitale-api --region asia-southeast1 --update-env-vars REQUIRE_PROXY_SECRET=true` rồi kiểm:
- `https://vitale-api-xvnokt7hza-as.a.run.app/api/v1/collections` ⇒ `403`
- `https://vitale.com.vn/api/v1/collections` ⇒ `200`

Hỏng thì tôi đặt lại `REQUIRE_PROXY_SECRET=false`.

### 3.5 🧑 Dọn nhỏ trên Cloudflare
1. `vitale` → **Settings** → **Domains & Routes**. Dòng `vitale.<tên tài khoản>.workers.dev` đang bật thì **Disable**. Lý do: tránh Google lập chỉ mục bản trùng, và đăng nhập ở đó không chạy.
2. Không bắt buộc — muốn ô **Proxy Cloudflare** trên trang Sức khoẻ có số:
   - làm mục 4 của `docs/v3/V3-21-HUONG-DAN-SUC-KHOE.md`: tạo token Cloudflare chỉ đọc Analytics, đặt `CF_ANALYTICS_TOKEN`, `CF_ACCOUNT_ID`, `CF_ZONE_ID` lên Cloud Run (bạn tự đặt vì có token);
   - mục 2 cùng file dành cho ô Cloud Run.

### 3.6 Sau 7 ngày chạy ổn
1. 🧑 Cloud Run → **Manage custom domains** → xoá mapping `api.vitale.com.vn`.
2. 🧑 Cloudflare DNS → xoá bản ghi CNAME `api`.
3. 🧑 Google và Facebook: xoá các redirect URI có `api.vitale.com.vn`.
4. 🤖 Nhắn «nâng HSTS». Tôi nâng HSTS từ 1 ngày lên 1 năm (V4-08), commit, push, deploy.

---

## Phần 4 — Bật bán gói Premium (khi bạn muốn bán)

Cần có trước:
- Phần 3 đã xong.
- Người đứng tên tài khoản nhận tiền đã làm theo `docs/v4/11-HUONG-DAN-NGUOI-DUNG-TEN.md` và gửi bạn các key qua kênh riêng.

### 4.1 🧑 Bật chế độ thử (sandbox)
Chỉ email của bạn thấy nút mua. Lệnh có bí mật nên bạn tự chạy:
```powershell
gcloud run services update vitale-api --region asia-southeast1 --update-env-vars "PAYPAL_ENV=sandbox,PAYPAL_CLIENT_ID=<id sandbox>,PAYPAL_CLIENT_SECRET=<secret sandbox>,PAYPAL_WEBHOOK_ID=<webhook id sandbox>,SEPAY_WEBHOOK_SECRET=<secret SePay>,VIETQR_ACCOUNT_NO=<số TK MB>,VIETQR_ACCOUNT_NAME=<TÊN CHỦ TK>,PAYMENTS_TEST_EMAILS=<email của bạn>,PAYMENTS_ENABLED=true"
```
- Giá trị nào có dấu phẩy thì nhắn tôi trước — cần viết lệnh khác.
- Webhook PayPal sandbox trỏ `https://vitale.com.vn/api/v1/payments/paypal/webhook`.
- Thư báo đơn gửi về `REQUESTS_NOTIFY_EMAIL` (đã có). Muốn email khác thì thêm `PAYMENT_NOTIFY_EMAIL=…`.

### 4.2 🧑 PayPal sandbox: 4 tình huống
Dùng tài khoản người mua sandbox:
1. Mua thành công.
2. Huỷ ở trang PayPal.
3. Duyệt xong đóng tab ngay ⇒ chờ 1 phút ⇒ đơn vẫn "đã trả".
4. Hoàn tiền từ dashboard sandbox ⇒ đơn "đã hoàn".

Ghi lại **mã đơn `VTL…` và giờ** từng lần, gửi tôi.

🤖 Tôi đưa 1 câu SQL chỉ đọc để bạn chạy ở Neon. Bạn dán kết quả (che email). Tôi chốt các chỗ còn đánh dấu [SANDBOX] (FINDINGS V4-009) và sửa code nếu cần.

### 4.3 🧑 SePay chế độ thử
1. Tạo 1 đơn chuyển khoản QR bằng tài khoản của bạn.
2. my.sepay.vn → **giả lập giao dịch** (Test mode), nội dung là mã `VTL…` của đơn ⇒ ✅ đơn thành "đã trả".
3. Thử 1 giao dịch thật 100.000 đ. Người đứng tên chuyển trả lại sau.

### 4.4 🧑 Manager thử trang Thanh toán (V4-20)
Đăng nhập tài khoản Manager → **Thanh toán** (`/admin/payments`). Trên dữ liệu thử, bấm thử:
- nút **Kích hoạt tay**;
- tab **Giao dịch chưa khớp** → nút **Gán**;
- nút **Đã hoàn tiền**.

### 4.5 🧑 + 🤖 Bán thật
1. 🧑 Neon tạo branch sao lưu mới.
2. 🧑 Đổi sang key **live**, vẫn giữ `PAYMENTS_TEST_EMAILS`:
   ```powershell
   gcloud run services update vitale-api --region asia-southeast1 --update-env-vars "PAYPAL_ENV=live,PAYPAL_CLIENT_ID=<id live>,PAYPAL_CLIENT_SECRET=<secret live>,PAYPAL_WEBHOOK_ID=<webhook id live>"
   ```
   Webhook live trỏ `https://vitale.com.vn/api/v1/payments/paypal/webhook`, đủ 7 sự kiện như hướng dẫn người đứng tên.
3. 🧑 Mua thật 4,99 USD (PayPal) và 100.000 đ (QR), rồi hoàn lại:
   - PayPal: giao dịch → **Refund**;
   - MB: người đứng tên chuyển trả.

   Sau đó bấm **Đã hoàn tiền** trên trang Thanh toán.
4. 🤖 Nhắn «mở bán». Tôi chạy `gcloud run services update vitale-api --region asia-southeast1 --remove-env-vars PAYMENTS_TEST_EMAILS` (không có bí mật) ⇒ mọi người thấy nút mua.
5. 🤖 Nhắn «mở sitemap premium». Tôi merge nhánh `v4-22-sitemap` vào `main` và push, để Google thấy trang Premium.
6. 🧑 7 ngày đầu: mỗi ngày xem tab **Giao dịch chưa khớp** và PayPal → **Activity**.

Tắt khẩn cấp: `--update-env-vars PAYMENTS_ENABLED=false`. Nút mua biến mất; đơn và gói đã có vẫn giữ.

---

## Phần 5 — Việc cần bạn duyệt / trả lời (không chặn deploy)

Tôi đã làm theo **mặc định** ở cột phải. Bạn trả lời khi rảnh.

| # | Cần bạn | Mặc định tôi đã chọn |
|---|---|---|
| 1 | Duyệt bảng Bước 0 của V4-24 (file đã xoá / gói đã gỡ, xem `PROGRESS.md`). File `data_export_vi.csv` có xoá không? | Giữ file |
| 2 | Duyệt bảng Bước 0 của V4-27: xoá tài khoản vĩnh viễn thì xoá / ẩn / giữ bảng nào | Như bảng |
| 3 | Búp bê đã quét QR của tài khoản bị xoá vĩnh viễn: (a) giữ nguyên, hay (b) thu hồi để người khác quét lại? | (a) giữ |
| 4 | Xem 12 video hiệu ứng mở khoá ở `Desktop\ViTale-review\v4-19` | Đã đưa lên site |
| 5 | Xem 5 cặp ảnh cũ / mới ở `frontend\.tmp-v4-12` (`old-*.png` / `new-*.png`) | Đã thay |
| 6 | Mở `vitale.com.vn` → F12 → **Network** → lọc `glb`. Model tải từ `vitale.com.vn/models/…` hay từ R2? Nếu R2 thì nhắn tôi để hướng dẫn upload bản nhẹ | — |
| 7 | Đọc `/terms` mục 5 và `/privacy` (Thanh toán, Thời gian lưu giữ), bản EN + VI. Có ghi tên người bán / nhận tiền không? | Không ghi tên |
| 8 | Chọn 1 tên cho mỗi loại phiếu (đang lệch giữa form / Hồ sơ / thư — FINDINGS V4-011) | Để nguyên |
| 9 | Giới hạn thư "Quên mật khẩu" tối đa 3 thư / địa chỉ / ngày? (V4-008) | Không giới hạn thêm |
| 10 | Số liệu chi phí: Neon CU-giờ tháng này, phút GitHub Actions, ký tự TTS MiniMax / ngày | — |

---

## Phần 6 — Lịch sau deploy
- **Ngày hôm sau**: admin → **Hệ thống → Lỗi** (`/admin/system/errors`), xem có lỗi mới không. Có thì chụp gửi tôi, che email.
- **+7 ngày sau Phần 3**: làm 3.6.
- **+7 ngày sau Phần 2, nếu ổn** (không bắt buộc): nhắn «dọn file nguồn cũ». Tôi xoá 13 file zip nguồn cũ (có file bí mật dev) trong bucket `run-sources-vitale-prod-510701-asia-southeast1`. Các file này chỉ dùng lúc build, xoá không ảnh hưởng web.
- **+30 ngày sau deploy**: nhắn «xoá file cũ V4-002». Tôi xoá `nangtam.glb` và ảnh nền cũ.

---

## Quay lại khi có sự cố

| Hỏng gì | Làm gì |
|---|---|
| Build frontend lỗi | Không cần làm gì: web vẫn chạy bản cũ. Gửi tôi log build. Gấp thì đặt Deploy command lại lệnh cũ (bước 2.1). |
| Frontend mới lỗi nặng | Cloudflare → `vitale` → **Deployments** → bản trước → **Rollback**. |
| Backend mới lỗi | 🤖 «quay BE về bản trước». Tôi chạy `gcloud run services update-traffic vitale-api --region asia-southeast1 --to-revisions=<bản tạo ở bước 1.4>=100`. Code cũ chạy được trên DB mới vì 5 migration chỉ thêm bảng/cột và chuẩn hoá dữ liệu; chỉ link email gửi trong lúc chạy bản mới là không dùng được. |
| Migration lỗi khi deploy | Bản mới không lên, bản cũ vẫn chạy. 🤖 Tôi đọc log, sửa. |
| Dữ liệu sai | Báo tôi trước. Neon → **Restore** về thời điểm trước deploy, hoặc dùng branch `truoc-v4-1710`. |
| Proxy lỗi | 🧑 `NEXT_PUBLIC_API_URL=https://api.vitale.com.vn/api/v1` + Retry build. 🤖 `REQUIRE_PROXY_SECRET=false`. |
| Thanh toán lỗi | `PAYMENTS_ENABLED=false`. |

## Tôi giúp được / không giúp được
- **Được**:
  - push code;
  - chạy lệnh `gcloud` không chứa bí mật (deploy backend, bật/tắt migrate, `OAUTH_CALLBACK_UNDER_API`, `REQUIRE_PROXY_SECRET`, mở bán, quay bản cũ, đọc log, đọc tên biến);
  - mọi bước "kiểm" bằng lệnh chỉ đọc;
  - viết SQL kiểm tra cho bạn chạy ở Neon, đọc kết quả bạn dán (đã che email);
  - sửa code khi có lỗi;
  - V4-09 commit 2, merge sitemap, nâng HSTS, dọn file cũ.
- **Không**:
  - nhập bí mật (sẽ đi qua máy chủ AI);
  - bấm dashboard Cloudflare / Neon / GitHub / Google / Facebook / PayPal / SePay;
  - chạy lệnh ghi vào DB production;
  - thanh toán thật.
