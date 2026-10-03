# 03 — Bổ sung đợt 2 (2026-10-02): quyết định + hợp đồng MỚI

> Quy tắc của chủ dự án: **không sửa task V00–V25 đã viết**. Mọi thay đổi chồng lên chúng nằm trong các task V26+ chạy SAU V25.
> File này BỔ SUNG cho `00-DECISIONS.md` và `01-CONTRACTS.md`; chỗ nào khác nhau thì file này thắng (vì chạy sau).

---

## Quyết định mới

### D14. Dùng thử Trợ lý 3D không cần đăng nhập, khoá theo IP
- Ai cũng vào được màn Trợ lý 3D (không còn màn chặn "phải sở hữu búp bê" ngay từ đầu).
- **Khách thử** (chưa đăng nhập, HOẶC đã đăng nhập nhưng chưa sở hữu búp bê): được **2 câu hỏi / địa chỉ IP / 30 ngày** (cấu hình `GUEST_CHAT_LIMIT`, `GUEST_CHAT_WINDOW_HOURS`).
  Đếm ở SERVER theo IP (băm HMAC, không lưu IP thô) ⇒ xoá cookie/đổi trình duyệt không reset được.
- Hết lượt ⇒ khung chat khoá, chỉ còn nút "Quét QR trên thiệp để mở khoá" (và đăng nhập nếu chưa). Mở khoá xong = **chủ búp bê** ⇒ không giới hạn câu hỏi thử (vẫn chịu rate limit chung 20–30 câu/phút).
- Khách thử luôn thấy model mặc định (Nàng Tấm). Lỗi phía AI (503) ⇒ hoàn lại lượt.
- Server PHẢI chặn (hiện tại chỉ frontend chặn ⇒ gọi thẳng API là chat miễn phí không giới hạn — phát hiện N-25).
- Rủi ro đã chấp nhận: khách cùng Wi-Fi khách sạn chung 1 IP ⇒ chung 2 lượt. Nếu thấy phàn nàn, tăng `GUEST_CHAT_LIMIT` (không cần sửa code).

### D15. Quản lý mã QR chặt chẽ
- Mã QR thuộc **lô** (`doll_token_batches`). Mỗi lô: búp bê, tên, ghi chú, số lượng, người tạo, ngày tạo, lần xuất/in gần nhất.
- Mỗi mã có **lịch sử** (`doll_token_events`): tạo, xuất file, đánh dấu đã in, mở khoá (ai), thu hồi (ai, lý do), khôi phục, chuyển chủ, sửa ghi chú, xoá.
- CRUD đầy đủ (Manager):
  - **Tạo**: theo lô (1–1000 mã/lô).
  - **Xem**: trang QR toàn cục (mọi búp bê) lọc trạng thái/lô/búp bê/ngày/đã in/tìm mã/email chủ (dạng che); chi tiết 1 mã + lịch sử.
  - **Sửa**: ghi chú mã, tên/ghi chú lô, hạn dùng (gia hạn), đánh dấu đã in; thu hồi; **khôi phục** mã đã thu hồi CHƯA từng có chủ; **chuyển chủ** sang tài khoản khác theo email (hỗ trợ khách mua hộ/tặng).
  - **Xoá cứng**: CHỈ mã chưa từng xuất file/in và chưa có chủ (tạo nhầm). Còn lại phải thu hồi.
  - **Thao tác hàng loạt**: chọn nhiều mã hoặc cả lô ⇒ thu hồi / đánh dấu đã in / xuất / xoá (theo luật trên, mã không đủ điều kiện bị bỏ qua và báo lại).
- **Tải hàng loạt**: theo lô hoặc danh sách chọn ⇒ file ZIP gồm PNG + SVG từng mã (tên file = 6 ký tự cuối mã), `manifest.csv`, và `print-sheet.html` (thiệp A4 in sẵn). Tối đa 1000 mã/lần. Mỗi lần tải ghi event `exported` cho từng mã.
- Mã đầy đủ chỉ Manager thấy; mọi lần xem/tải đều ghi nhật ký. Chống dò mã: claim sai 10 lần/giờ/IP ⇒ khoá claim IP đó 1 giờ.

### D16. Phân trang thống nhất cho mọi danh sách admin
- Mọi endpoint danh sách admin: `?page=1&pageSize=20` (cho phép 10/20/50/100, mặc định 20, tối đa 100), trả `{ items, total, page, pageSize }`.
- Mọi trang danh sách admin dùng chung component `AdminPagination` (đầu/trước/số trang/sau/cuối, chọn số dòng, "Hiển thị 21–40 / 356"), đồng bộ `?page=&pageSize=` lên URL.
- Không còn trang admin nào tải toàn bộ bảng về rồi lọc phía trình duyệt.

---

## Hợp đồng mới

### Mã lỗi mới
| errorCode | HTTP | Khi nào | Task |
|---|---|---|---|
| `GUEST_LIMIT_REACHED` | 403 | Khách thử hết lượt; `details: { limit, resetAt }` | V26 |
| `CLAIM_TEMPORARILY_BLOCKED` | 429 | IP nhập sai mã QR quá 10 lần/giờ; `details.retryAfterSeconds` | V27 |
| `TOKEN_NOT_DELETABLE` | 409 | Xoá cứng mã đã xuất/in/có chủ | V27 |
| `TOKEN_NOT_RESTORABLE` | 409 | Khôi phục mã đã từng có chủ / chưa thu hồi | V27 |
| `TRANSFER_TARGET_NOT_FOUND` | 404 | Chuyển chủ tới email không có tài khoản đã đăng ký | V27 |
| `EXPORT_TOO_LARGE` | 400 | Tải > 1000 mã một lần | V27 |

### DB mới
**`guest_chat_usage`** (V26): `ip_hash` text PK (HMAC-SHA256 hex của IP, khoá = `JWT_SECRET`-độc-lập: biến `GUEST_IP_HASH_KEY`, thiếu thì dùng `STAFF_SECRET_KEY`) · `count` int · `first_at` timestamptz · `last_at` timestamptz.

**`doll_token_batches`** (V27): `id` uuid PK · `product_id` uuid FK products · `label` text not null (unique theo product) · `note` text null · `quantity` int · `created_by_staff_id` uuid null · `created_at` · `last_exported_at` timestamptz null · `printed_at` timestamptz null.

**`doll_tokens`** thêm (V27): `batch_id` uuid null FK batches (migration tạo lô từ `batch_label` cũ — giữ cột `batch_label` làm bản sao tên để không phá code V07) · `note` text null · `printed_at` timestamptz null · `exported_at` timestamptz null (lần xuất ĐẦU).

**`doll_token_events`** (V27): `id` uuid PK · `token_id` uuid FK CASCADE · `kind` text (`created|exported|printed|claimed|revoked|restored|transferred|noted|expiry_changed`) · `staff_id` uuid null · `traveler_id` uuid null · `detail` text null (≤ 500, KHÔNG chứa chuỗi mã) · `created_at`. Index (token_id, created_at).

**`claim_failures`** (V27): `ip_hash` text PK · `count` int · `window_start` timestamptz.

### API mới / đổi
| Method & path | Ai | Mô tả | Task |
|---|---|---|---|
| GET `/api/v1/chat/quota` | ai cũng gọi | `{ mode: "owner" \| "guest", limit, remaining, resetAt }` (owner ⇒ limit/remaining null) | V26 |
| POST `/chat/message`, `/chat/stream` | | khách thử hết lượt ⇒ 403 `GUEST_LIMIT_REACHED` (stream: trả JSON TRƯỚC khi mở SSE) | V26 |
| GET `/api/v1/admin/qr/tokens` | Manager | lọc `productId, batchId, status, printed=true\|false, from, to, search` (mã hoặc 6 ký tự cuối), `ownerEmail` (khớp chính xác, không phân biệt hoa thường), phân trang D16 ⇒ `TokenDto` + `batchId, note, printedAt, exportedAt, productName` | V27 |
| GET `/api/v1/admin/qr/tokens/{id}` | Manager | TokenDto mở rộng + `events: [{ kind, staffName, detail, createdAt }]` | V27 |
| PATCH `/api/v1/admin/qr/tokens/{id}` | Manager | `{ note?, expiresAt? }` (expiresAt chỉ được LÙI về sau, ≤ 10 năm) | V27 |
| POST `/api/v1/admin/qr/tokens/{id}/revoke` | Manager | `{ reason }` | V27 |
| POST `/api/v1/admin/qr/tokens/{id}/restore` | Manager | `{ reason }` | V27 |
| POST `/api/v1/admin/qr/tokens/{id}/transfer` | Manager | `{ email, reason }` ⇒ chủ mới; búp bê thành active của chủ mới nếu họ chưa có active | V27 |
| DELETE `/api/v1/admin/qr/tokens/{id}` | Manager | xoá cứng theo luật D15 | V27 |
| POST `/api/v1/admin/qr/tokens/bulk` | Manager | `{ action: "revoke"\|"markPrinted"\|"delete", tokenIds?: [], batchId?: guid, reason? }` ⇒ `{ succeeded: n, skipped: [{ id, reason }] }` (tối đa 1000) | V27 |
| POST `/api/v1/admin/qr/export` | Manager | `{ tokenIds?: [], batchId?: guid, includeRevoked: false }` ⇒ `application/zip` | V27 |
| GET `/api/v1/admin/qr/batches?productId=` | Manager | phân trang; `{ id, productId, productName, label, note, quantity, counts: {available, claimed, revoked, expired}, createdAt, createdBy, lastExportedAt, printedAt }` | V27 |
| POST `/api/v1/admin/qr/batches` | Manager | `{ productId, count, label?, note? }` ⇒ tạo lô + mã (thay cho POST `/admin/dolls/{id}/tokens` của V07 — endpoint cũ GIỮ, gọi chung service) | V27 |
| PATCH `/api/v1/admin/qr/batches/{id}` | Manager | `{ label?, note? }` | V27 |
| (mọi endpoint danh sách admin) | | chuẩn D16 | V29 |

### Biến môi trường mới
`GUEST_CHAT_LIMIT` (mặc định 2) · `GUEST_CHAT_WINDOW_HOURS` (mặc định 720) · `GUEST_IP_HASH_KEY` (tuỳ chọn, 32 byte base64) · `NEXT_PUBLIC_DEFAULT_MODEL_URL` (URL R2 của model Nàng Tấm cho khách thử).

---

## D17. Lô QR 01 đã sinh TRƯỚC để in (2026-10-02) — ràng buộc cho mọi task sau
- 50 mã cho búp bê Nàng Tấm (`doll_id = 44444444-0000-0000-0000-000000000001`) + 1 mã kiểm thử, ký bằng `DOLL_TOKEN_HMAC_SECRET` hiện tại.
  File (KHÔNG commit — thư mục bị git bỏ qua): `Claude outputs/qr-lo-01-nang-tam/` (`gui-designer/` gửi designer, `noi-bo/` gồm CSV, SQL, mã kiểm thử).
- Nội dung QR: `https://vitale.com.vn/scan#t=VID-…` ⇒ BẮT BUỘC:
  1. Production `FrontendUrl` = `https://vitale.com.vn` và tên miền gốc (không `www`) phải phục vụ trang `/scan` (nếu chuyển hướng sang `www`, phần `#t=` vẫn được trình duyệt giữ).
  2. Trang `/scan` (V11) phải chạy TRƯỚC khi bán hộp đầu tiên.
  3. `DOLL_TOKEN_HMAC_SECRET` trên server = giá trị hiện tại, KHÔNG được đổi.
  4. Chạy `noi-bo/nhap-vao-db.sql` trên DB dev VÀ DB production (an toàn khi chạy lại).
  5. Không task nào được đổi định dạng token, thuật toán ký, hay xoá các mã này. V27 sẽ gom chúng vào lô `legacy` — Manager đổi tên lô thành "Lô 01 — Nàng Tấm".
