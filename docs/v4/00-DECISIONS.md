# 00 — Quyết định đợt 4 (nguồn sự thật, agent không được đổi)

Ngày chốt: 2026-10-14 → 15. Người chốt: chủ dự án (Bình), qua hỏi–đáp với Claude (bản ghi đầy đủ: `00-KIEM-KE-VA-KE-HOACH.md` mục D, `10-THANH-TOAN-PREMIUM.md` mục 1 và 14).
Chỗ nào khác `docs/v3/00-DECISIONS.md` thì **file này thắng**. Lời dặn trực tiếp của chủ dự án luôn thắng file này.

---

## F — Bảo mật, chi phí, chat (đợt 1–2)

| # | Quyết định | Mã gốc | Task |
|---|---|---|---|
| F1 | Frontend là **Cloudflare Worker static assets** `vitale` (Workers Builds, root `frontend`, build `npm ci && npm run build`). Lệnh deploy hiện tại `npx wrangler deploy --assets=out --name vitale --compatibility-date=2026-10-05`; sau V4-09 là `npx wrangler deploy` với `frontend/wrangler.jsonc`. | Q1, E1 | V4-09 |
| F2 | Cloud Run `vitale-api` **`max-instances=1`** (bỏ lo 2FA trong RAM — L4). | Q8 | Đợt 0 |
| F3 | Đo sức khoẻ **12 giờ/lần** (`17 */12 * * *`), gọi thẳng `api.vitale.com.vn` tới khi proxy chạy (V4-09 đổi về `vitale.com.vn`). | E5 cũ, E5 | V4-00, V4-09, V4-10 |
| F4 | Đăng nhập/đăng ký: **không** chặn dò email, **không** khoá tài khoản theo số lần sai; lỗi do người dùng ⇒ nói rõ cần làm gì; lỗi server ⇒ 1 câu chung; luồng đăng nhập giữ nguyên; có "Quên mật khẩu" + nút gửi lại email xác minh. | Q6 | V4-03 |
| F5 | Giọng đọc (TTS) API **chỉ cho người đã đăng nhập**. Khách nghe giọng ở **3 câu demo + 2 chấm vàng** bằng **MP3 làm sẵn** (file tĩnh). | E2 cũ, F.1 (D+E) | V4-07 |
| F6 | Trần TTS: **20.000 ký tự/người/ngày**, **300.000 ký tự/ngày toàn hệ thống** (ngày theo giờ VN). | Q4 | V4-07 |
| F7 | **Không lưu** file âm thanh câu trả lời AI ở đâu cả (không R2, không cache server). | F.1 | V4-07 |
| F8 | Hết lượt giọng trong ngày ⇒ chữ vẫn đủ + **1 dòng nhỏ** báo. | E6 cũ | V4-07 |
| F9 | Facebook không trả email ⇒ **không tạo tài khoản**, chỉ báo rõ cách khác. | E2 | V4-02 |
| F10 | Chấm vàng production: chạy 4 câu `INSERT` (`docs/v4/sql/0.5-nap-cham-vang.sql`), giữ 3 chủ đề cũ. | E3 | Đợt 0 |
| F11 | **C1** — mỗi câu hỏi gửi thành công trừ **đúng 1 lượt**; token chỉ để thống kê + ngân sách toàn hệ thống. (Thay quyết định 12/10 "mỗi câu ≥ 1 lượt".) | 14/10 | V4-04 |
| F12 | **C2** — câu gõ khi chưa đăng nhập: **không tự gửi** sau đăng nhập; hiện thẻ "Hỏi Nàng Tấm" 1 chạm; lưu `localStorage` **24 giờ**; đăng xuất xoá. | 14/10 | V4-05 |
| F13 | Riêng tư: giữ chat và toạ độ GPS check-in **12 tháng**; xoá vĩnh viễn tài khoản ⇒ xoá cả chat, check-in, **tem**. | Q9 | V4-27 |
| F14 | Turnstile/CAPTCHA **để sau**; chống lạm dụng email bằng bỏ tên khỏi thư + trần 3 thư/địa chỉ/24 giờ. | Q7 | V4-13 |
| F15 | Không làm: S8, S11, L2, L4, L8, cache biên cho API (P1). | — | — |
| F16 | Không đổi link QR `/scan#t=`, `DOLL_TOKEN_HMAC_SECRET`, định dạng token QR. | luật dự án | mọi task |

## D — Thanh toán Premium
D1–D12 ở `10-THANH-TOAN-PREMIUM.md` mục 1 (Premium 30 ngày = quyền chat nhóm Premium; 4,99 USD PayPal / 100.000 đ chuyển khoản MB qua SePay; không tự gia hạn, mua thêm cộng dồn; phải đăng nhập + xác minh email; có búp bê ⇒ ẩn nút mua; thẻ "Bản online"; hiệu ứng mới có bước duyệt; hoàn tiền theo phương án a — Manager làm tay; thư cho khách + Manager; ngoại lệ làm tay; chưa đăng ký kinh doanh).

| # | Bổ sung 15/10 | Task |
|---|---|---|
| D13 | Trang mua là **màn `premium`** của site khách (`ActiveScreen`), URL `/{lang}/premium`; trạng thái phụ bằng query `?return=CODE`, `?cancelled=CODE`, `?qr=CODE` — không có route con. | V4-18 |
| D14 | `offer` trả thêm `premiumDailyLimit` để FE không viết cứng số câu. | V4-15, V4-18 |
| D15 | Manager gán giao dịch chưa khớp theo **mã `VTL…` hoặc email** (email ⇒ tạo đơn mới rồi kích hoạt). | V4-20 |

## G — Đề xuất của Claude, **chờ chủ dự án duyệt** (task đã viết theo mặc định ghi ở cột 3)

| # | Đề xuất | Mặc định trong task nếu chưa trả lời |
|---|---|---|
| G1 | Biến `PAYMENTS_TEST_EMAILS`: khác rỗng ⇒ chỉ các email đó mua được — để thử PayPal sandbox / SePay **trên production** mà khách thật không thấy nút mua (vì webhook cần địa chỉ công khai). | Có làm (V4-14). Không duyệt ⇒ bỏ bước đó, chủ dự án chọn cách thử khác. |
| G2 | Tài khoản bị xoá vĩnh viễn: búp bê đã quét QR — giữ hay thu hồi để chủ mới quét lại? | Giữ nguyên (V4-27). |
| G3 | Trần 3 thư/địa chỉ/24 giờ có áp cho "Quên mật khẩu" không? | Không áp (V4-13). |
| G4 | File `data_export_vi.csv` ở gốc repo (dữ liệu KB 140 dòng): giữ hay xoá? | Giữ (V4-24). |
| G5 | Ghi tên người bán / người nhận tiền trên trang Điều khoản? | Không ghi tên riêng (V4-21). |
| G6 | V4-07 dùng `npx --yes tsx` cho script sinh MP3 (thay `.mjs` ghi ở bản kiểm kê) vì cần import file TypeScript dùng chung với web — không thêm gói vào `package.json`. | Như vậy. |
| G7 | V4-07 sửa cách cắt câu của giọng đọc: đoạn cuối nhiều câu được tách nhỏ (để khớp MP3 tĩnh bất kể tốc độ chữ đến). | Như vậy. |
