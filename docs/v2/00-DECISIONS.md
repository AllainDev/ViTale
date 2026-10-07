# 00 — Quyết định đã chốt (nguồn sự thật, agent không được đổi)

Ngày chốt: 2026-10-02. Người chốt: chủ dự án (Binh). Mọi mục ở đây đã được hỏi và trả lời.

---

## D1. Hai vai trò nhân viên, TÁCH HẲN
| Role | Tên hiển thị | Được làm | KHÔNG được làm |
|---|---|---|---|
| `Admin` | Quản trị kỹ thuật | Người dùng (khách) — xem/sửa/khoá/xoá…; tài khoản nhân viên + role; sức khoẻ hệ thống; nhật ký lỗi; nhật ký thao tác; phiếu loại **Hỗ trợ tài khoản** | Sản phẩm, búp bê, model 3D, mã QR, khu vực, điểm check-in, phiếu đặt hàng/hỏi SP/khác, thống kê kinh doanh |
| `Manager` | Quản lý kinh doanh | Sản phẩm, búp bê, ảnh, model 3D, mã QR (tạo/in/thu hồi), khu vực, điểm check-in, phiếu **Đặt hàng / Hỏi sản phẩm / Khác**, thống kê kinh doanh | Mọi thứ của Admin |

- Chủ dự án muốn làm cả hai thì dùng **2 tài khoản**. Không có role thứ ba, không có "toàn quyền".
- Cả hai role đều tự làm được: đổi mật khẩu của mình, xem/thu hồi phiên của mình, tạo lại mã khôi phục 2FA.
- Gọi sai quyền → HTTP **403** mã `FORBIDDEN_ROLE` (không phải 401). Chưa đăng nhập → **401** `STAFF_UNAUTHENTICATED`.
- Manager xem phiếu thấy tên/email/điện thoại khách **ghi trong phiếu** (cần để liên hệ), nhưng không vào được trang quản lý người dùng.

## D2. Đăng nhập nhân viên: cookie HttpOnly + 2FA BẮT BUỘC
- Bỏ hoàn toàn JWT admin trong `localStorage` và cookie `admin_session` đọc được bằng JS (F-017).
- **Phiên server-side**: chuỗi ngẫu nhiên 32 byte trong cookie `vitale_staff` (HttpOnly, Secure, Path `/api/v1/admin`);
  DB chỉ lưu SHA-256 của chuỗi đó. Thu hồi có hiệu lực ngay. Đổi role/khoá tài khoản có hiệu lực ngay ở request kế tiếp.
- Thời hạn: tuyệt đối **8 giờ**; không thao tác **30 phút** → hết phiên.
- **2FA TOTP** (Google Authenticator/Authy/1Password), 6 số, 30 giây, cho lệch ±1 bước, chặn dùng lại cùng một mã.
  Lần đăng nhập đầu: bắt buộc quét QR đăng ký 2FA. Có 10 mã khôi phục dùng 1 lần.
- Sai mật khẩu/mã 5 lần liên tiếp → khoá tài khoản 15 phút. Thông báo lỗi luôn chung chung ("Sai thông tin đăng nhập") —
  không lộ tài khoản có tồn tại hay đang bị khoá.
- Mật khẩu nhân viên tối thiểu **12 ký tự**. Tài khoản được tạo/đặt lại bởi người khác ⇒ bắt buộc đổi mật khẩu khi đăng nhập.
- Chống CSRF: mọi request không phải GET tới `/api/v1/admin/*` phải có header `X-ViTale-Staff: 1`.
- Mọi đăng nhập (thành công/thất bại) và mọi thao tác thay đổi dữ liệu của nhân viên được ghi `staff_audit_logs`.
- Tài khoản `admin/123456` cũ: sau migration bị đánh dấu **bắt buộc đổi mật khẩu + đăng ký 2FA** (F-038).
- Không có cờ tắt 2FA ở môi trường nào. Integration test tạo phiên trực tiếp trong DB (xem V04).

## D3. Búp bê ↔ Model 3D ↔ Mã QR liên kết chặt
- 1 búp bê (`products`, `product_type = Doll`) có **đúng 0 hoặc 1** model 3D qua `products.model_id` (giữ từ P03a).
  Cột thừa `characters.product_id` bị bỏ.
- Chỉ tạo được mã QR khi búp bê: chưa xoá + đã gắn model + model đã có file trên R2. ⇒ quét mã nào cũng ra được model.
- Mã QR có trạng thái rõ: `Available` (chưa ai nhận) / `Claimed` (đã gắn tài khoản) / `Revoked` (thu hồi, có lý do) / `Expired`.
  Không dùng `is_used` để biểu diễn "thu hồi" nữa.
- Không xoá được model đang gắn với búp bê. Xoá mềm búp bê không làm mất búp bê của người đã sở hữu.
- **Manager luôn CRUD được** cả 3 phần: búp bê (sản phẩm), model 3D (thư viện), mã QR.

## D4. Model 3D lưu trên Cloudflare R2, không add cứng
- File `.glb` upload từ trình duyệt THẲNG lên R2 bằng URL ký sẵn (presigned PUT, 15 phút), tối đa **50 MB**.
- Sau khi upload, backend xác minh: object tồn tại, đúng kích thước, 4 byte đầu là `glTF`. Đạt mới ghi `model_url`.
- Key: `models/{characterId}/{unixSeconds}-{8 hex}.glb`. Prefix `models/` KHÔNG được nằm dưới lifecycle rule xoá tự động.
- `frontend/public/models/nangtam.glb` chỉ còn là **dự phòng khi dev offline**; dữ liệu thật dùng URL R2.

## D5. Đổi giữa các búp bê đã sở hữu (BỔ SUNG tính năng)
- Ở màn Trợ lý 3D có nút chọn búp bê. Chọn búp bê nào thì model 3D của búp bê đó hiện và trò chuyện.
- Lựa chọn lưu ở server (`travelers.active_doll_id`) để đổi thiết bị vẫn giữ.
- Tên nhân vật trong chat = tên búp bê đang chọn (mặc định "Nàng Tấm").

## D6. Quét QR
- Nội dung QR in trên thiệp = `{FrontendUrl}/scan#t={token}` (token nằm sau `#` ⇒ không đi vào log máy chủ/Referer).
- Quét bằng camera điện thoại → mở thẳng trang `/scan` → mở khoá → chuyển tới màn Trợ lý 3D với đúng búp bê đó.
- Chưa đăng nhập: lưu mã tạm (24 giờ, trên trình duyệt) → màn đăng nhập → đăng nhập/đăng ký/Google/Facebook xong
  **tự động** mở khoá và chuyển tới model 3D. Không bắt khách quét lại.
- Mở khoá yêu cầu tài khoản ĐÃ ĐĂNG KÝ (khách ẩn danh không mở khoá được).
- Mã đã thuộc chính mình → báo "đã có trong bộ sưu tập" và vẫn mở model. Mã thuộc người khác → thông báo đơn giản.

## D7. Phiếu yêu cầu theo loại (không làm giỏ hàng/thanh toán)
| Loại (`type`) | Tên VI | Hàng đợi | Trường riêng | Luồng trạng thái |
|---|---|---|---|---|
| `Order` | Đặt hàng | Manager | búp bê, số lượng, nơi nhận (khách sạn/địa chỉ ở VN), ngày muốn nhận, SĐT/WhatsApp | `New → Contacted → Confirmed → Paid → Delivered`; mọi bước chưa kết thúc → `Cancelled` |
| `ProductQuestion` | Hỏi về sản phẩm | Manager | búp bê (tuỳ chọn) | `New → InProgress → Answered → Closed`; `Answered → InProgress` (mở lại) |
| `AccountSupport` | Hỗ trợ tài khoản | **Admin** | email tài khoản | `New → InProgress → Resolved → Closed`; `Resolved → InProgress` |
| `Other` | Khác / hợp tác | Manager | — | như `ProductQuestion` |

- Mỗi phiếu có mã ngắn `VT-XXXXXX` cho khách tra cứu qua email. Khách nhận email xác nhận (theo ngôn ngữ khách chọn).
- Nhân viên: nhận phiếu (gán cho mình), đổi trạng thái theo luồng, ghi chú nội bộ, xem lịch sử.

## D8. Thống kê = báo cáo số liệu (không làm tính năng đánh giá sao)
Manager: mã QR tạo/kích hoạt theo ngày & theo búp bê, tỉ lệ kích hoạt, phiếu theo loại/trạng thái, thời gian phản hồi,
check-in theo điểm/ngày, người dùng mới. Admin: sức khoẻ hệ thống, lỗi 24h, nhật ký thao tác.

## D9. Phong cách giao diện user: KẾT HỢP
- Giữ nguyên nền hiện tại (`AppBackground`), bảng màu hồng sen/vàng nón (DESIGN-BRIEF mục 3), font Fraunces / Nunito / Dancing Script.
- Thẻ, khung, panel, header, modal: **kính mờ (glassmorphism)** sáng, ấm.
- Nút, ô nhập, công tắc, chip: **nổi khối mềm (neumorphism)** trên nền kem.
- Thay thế điều cấm "glassmorphism" trong DESIGN-BRIEF mục 2 bằng quyết định này (V19 sửa brief).
- Tương phản chữ vẫn ≥ 4.5:1; có phương án dự phòng khi trình duyệt không hỗ trợ `backdrop-filter` hoặc người dùng bật giảm trong suốt.

## D10. Lỗi & nhật ký
- Mọi lỗi máy chủ (5xx) và lỗi client gửi lên được lưu bảng `app_error_logs` kèm `traceId` (giữ 30 ngày).
- Người dùng chỉ thấy câu ngắn theo ngôn ngữ ("Có lỗi xảy ra, vui lòng thử lại. Mã tra cứu: 4F2A9C1B").
  KHÔNG BAO GIỜ hiện thông báo kỹ thuật/nguyên văn từ server cho khách.
- Admin tra cứu lỗi theo mã tra cứu ở trang Nhật ký lỗi.

## D11. Bản đồ
- Bản đồ Hộ chiếu dùng ranh giới **34 tỉnh/thành sau sáp nhập 2025** (`frontend/public/data/vietnam-merged.geojson`, đã có).
- Luôn vẽ **Hoàng Sa** (thuộc TP. Đà Nẵng) và **Trường Sa** (thuộc Khánh Hòa) với nhãn tên quần đảo.
- Gắn điểm check-in vào tỉnh bằng mã tỉnh (`regions.province_code`), KHÔNG so khớp chuỗi mờ.

## D12. Ngôn ngữ
- Khách: EN mặc định, VI là bản thứ hai; ngoài trang chủ và tên riêng không trộn EN/VI (giữ quy tắc cũ).
- Admin: chỉ tiếng Việt.
- Tên nhân vật: **Nàng Tấm** (bảng thuật ngữ cũ ghi "Mai" là lỗi thời — V24 sửa).

## D13. Không làm trong đợt này
Giỏ hàng/thanh toán, đánh giá sao, ứng dụng di động, tách DB đọc/ghi, Redis (F-003), sửa chuỗi chat provider (F-007, F-009),
hạ tầng deploy Google Cloud (F-020, F-021).
