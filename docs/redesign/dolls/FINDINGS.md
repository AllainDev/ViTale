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
- **F5 (P03, đã fix trong commit P03):** `ProductImage.Id` được set bởi domain (`Guid.CreateVersion7()` trong `ProductImage.Create`), nhưng `ApplicationDbContext` không đánh `.ValueGeneratedNever()` → EF coi Id đã có = bản ghi cũ, sinh `UPDATE` thay vì `INSERT`, ném `DbUpdateConcurrencyException`. P01 đã tạo entity này mà quên cấu hình (so với `UserStamp`/`UserBadge` đã có `// F-025`). Fix: thêm `.ValueGeneratedNever()` cho `ProductImage.Id` trong `OnModelCreating` — một dòng, không đổi schema. Đã đính kèm trong commit P03 vì không fix thì endpoint POST images của P03 không thể pass verify.
- **F6 (P08):** `frontend/e2e/dolls.spec.ts` (P07 yêu cầu) chưa viết — cần dev server + browser thật để chạy Playwright. Logic auto-fill form Liên hệ đã cover qua unit test (`Canvas.test.tsx` → 5 case pass). Test e2e thực hiện sau khi owner xác nhận flow trên dev DB.
- **F7 (P09, lớn — đề xuất TASK-P10):** tên 31 điểm check-in trong Hộ chiếu AI chỉ có tiếng Anh ("Hoan Kiem Lake", "Temple of Literature"…)
  ⇒ ở chế độ VI vẫn hiện tiếng Anh; ngược lại "Trường ĐH FPT" hiện tiếng Việt ở chế độ EN. Cần thêm cột `name_vi` cho `checkpoints`
  (+ migration, seed tên Việt, API, Admin, frontend). Nên kiểm tra luôn story chapter / badge / voucher. → Kế hoạch: TASK-P10.
- **F8 (ĐÃ XỬ LÝ 2026-09-28: đổi hết thành Nàng Tấm):** tên trợ lý 3D trong giao diện vẫn là "Mai" ("Mai, your 3D guide", lời chào "Hi! I'm Mai") trong khi nhân vật 3D và thiệp là
  Nàng Tấm. Chủ dự án cần chọn tên thống nhất.
- **F9 (ĐÃ XỬ LÝ 2026-09-28: dùng vitale.vietnam@gmail.com):** email liên hệ trên web `hello@vitale.vn`, trên hộp in `vitale.vietnam@gmail.com` — cần thống nhất.
- **F10:** P08-REPORT mục 10 ghi "QUAN HỘ" (gõ nhầm) — dữ liệu thật là "QUAN HỌ", không ảnh hưởng.
