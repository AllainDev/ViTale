# FINDINGS — trang Búp bê (D10)

Lỗi/vấn đề phát hiện ngoài phạm vi task. KHÔNG tự sửa — chờ chủ dự án quyết.

- **F1 (quan trọng, trước P01):** working tree đang có nhiều thay đổi CHƯA commit từ các đợt redesign trước
  (22 file sửa thật như `Canvas.tsx`, `locales/en.ts`, `vi.ts`… và nhiều file mới chưa track: `components/journey/`,
  `site/BackToTop.tsx`, `public/brand/`, `public/models/nangtam.glb`…). Hơn 500 file khác chỉ báo "M" do khác ký tự xuống dòng (CRLF).
  Nếu task P04+ `git add Canvas.tsx` sẽ gom luôn thay đổi cũ vào commit D10. → Nên commit phần redesign cũ trước khi làm P01.
- **F2:** form Liên hệ chưa gửi lên server (`handleContactSubmit` chỉ hiện toast) — khách hỏi mua sẽ không tới được ai.
  Cần một task riêng (gửi email / lưu DB). Hộp in email `vitale.vietnam@gmail.com`.
- **F3:** loại yêu cầu Liên hệ trong code là general/press/support; hướng đã chốt trước đó là account/product/order. D10 chỉ thêm `product`.
- **F4:** `ALL_PRODUCTS` / `INITIAL_NODES` trong `data.ts` chứa sản phẩm mẫu không có thật (bùa chàm Sapa, hộp quà Sài Gòn) và giá kiểu "210k VND".
