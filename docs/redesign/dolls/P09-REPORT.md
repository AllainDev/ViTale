# P09-REPORT — Song ngữ rõ ràng + thiệp câu chuyện + QR trong hộp (2026-09-28)

Làm theo yêu cầu chủ dự án sau khi xem P00–P08 chạy thật. Kiểm tra bằng trình duyệt tự động (Playwright) trên
bản chạy thật (backend + PostgreSQL + Next dev), mọi màn khách thấy, cả EN và VI, có đăng nhập tài khoản demo.

## Lỗi quan trọng đã sửa
- **Trang Búp bê luôn dùng dữ liệu dự phòng, không đọc API:** `dollsApi.ts` nối cứng `/api/v1` trong khi `.env` đã có sẵn
  `/api/v1` ⇒ gọi `/api/v1/api/v1/collections` (404). Hệ quả: sửa ở Admin không hiện ra, trang chi tiết qua API báo
  "không tìm thấy". Đã chuẩn hoá URL.
- Lỗi console `fetchpriority` ⇒ `fetchPriority`.
- 2 lỗi lint có từ P06/P07 (`set-state-in-effect`) — thêm chú thích lý do như quy ước repo. `npm run lint`: 0 error.

## Song ngữ (ngoài trang chủ + tên riêng)
- Dòng chữ viết tay (font Dancing Script) giờ cùng ngôn ngữ: EN "Every doll carries a story." · VI "Mỗi búp bê, một câu chuyện."
  Footer EN "A journey through Vietnamese culture".
- Bỏ dòng "Meet Nàng Tấm" lặp ở khối nổi bật.
- "Trong hộp có gì" chỉ hiện 1 ngôn ngữ (trước hiện cả EN lẫn VI).
- Trang phục bản EN: "Quai thao hat (nón quai thao)", "Four-panel dress (áo tứ thân)", "Bodice (yếm)", "Silk sash", "Lotus flower".
- Mọi alt ảnh / nhãn nút gallery, lightbox dịch theo ngôn ngữ.
- Tiêu đề tab đổi theo ngôn ngữ và màn hình (Next chèn tiêu đề tĩnh muộn ⇒ `lib/useDocumentTitle.ts` theo dõi và đặt lại).
- Trang xác minh email: thông báo lỗi lưu theo khoá ⇒ đổi EN/VI vẫn đúng (trước kẹt tiếng Anh).
- Bản đồ Hộ chiếu (EN): bỏ tiền tố "TP." ở tên tỉnh/thành.
- Placeholder `[CẦN XÁC NHẬN: ...]` (địa chỉ, giờ mở cửa, số điện thoại) KHÔNG còn hiện cho khách: để rỗng, khối tự ẩn.

## Thiệp câu chuyện + QR trong hộp
- Ảnh "Her story" (mặt hộp mờ) thay bằng **thiệp minh hoạ** EN/VI dựng lại nét từ file bao bì gốc độ phân giải cao
  (`frontend/public/images/dolls/nang-tam/nang-tam-card-{en,vi}.webp`, nguồn dựng `docs/redesign/dolls/card-src/`).
  Ô QR trên thiệp chỉ là biểu tượng (không quét được) + chú thích "mã QR riêng đi kèm búp bê khi mua".
- "How she talks": 1) Mở hộp quà, tìm thiệp · 2) Quét mã QR trên thiệp · 3) Mở Hộ chiếu AI, trò chuyện 3D. Icon: Gift / QrCode / Chat.
- Sửa mọi câu "scan the tag / quét thẻ" thành thiệp QR trong hộp (trang Búp bê, cổng trợ lý 3D, câu chữ trang chủ, dữ liệu seed).
- Seeder: DB đã seed trước được sửa câu chữ bằng `REPLACE` chỉ khi còn nguyên câu cũ (không đè nội dung admin tự sửa).

## Kiểm chứng
- `tsc` 0 lỗi · `jest` 186/186 · `eslint` 0 error · `dotnet build` 0 lỗi.
- Quét văn bản hiển thị: EN chỉ còn chữ Việt ở tên riêng; VI chỉ còn tên thương hiệu/email ("ViTale", "Google", "Facebook").
- Chạy lại trên Windows: `.\scripts\verify.ps1`, rồi khởi động lại backend để seeder cập nhật câu chữ.

## Còn lại — xem FINDINGS F7–F10
