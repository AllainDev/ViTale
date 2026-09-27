# TASK-R05 — Các trang còn lại

Áp dụng token + component, KHÔNG thay đổi logic.

1. **Hộ chiếu AI** — trình bày như một cuốn hộ chiếu giấy: trang nền `giay-do` có đường kẻ mờ,
   các HeritageStamp đã sưu tầm (đậm) và chưa sưu tầm (mờ, nét đứt). Phần chat/AI giữ nguyên chức năng,
   chỉ đổi màu: bong bóng người dùng nền `vang-dat-dam` chữ `giay-do`; bong bóng AI nền `giay-do-dam` chữ `muc`.
2. **Trợ lý 3D** — khung canvas 3D giữ nguyên; bao quanh bằng viền 1px `vang-dat`, nền `giay-do-dam`.
   Nút điều khiển dùng Button. Có trạng thái loading bằng chữ rõ ràng ("Loading your guide…").
3. **Liên hệ** — form: input nền `giay-do` với viền 1px `vang-dat`, label phía trên, lỗi màu `do-son`
   kèm chữ giải thích. Thêm khối "Find us in Hanoi" (địa chỉ, giờ mở cửa `[CẦN XÁC NHẬN]`).
4. **Đăng nhập / Đăng ký** — thẻ giữa màn hình trên nền giấy, nút `primary` full width. Giữ nguyên flow auth.
5. **Trang lỗi 404** — nếu có: 1 câu + nút về trang chủ, một con dấu mờ trang trí.

## Tiêu chí hoàn thành
Mọi luồng cũ (đăng nhập, chat, xem 3D, gửi liên hệ) vẫn chạy. Không còn màu hard-code ngoài token. Build + lint sạch.

## Dừng lại
Báo cáo, chờ xác nhận.
