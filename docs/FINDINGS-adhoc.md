# FINDINGS — việc tự do (không thuộc plan)

Lỗi phát hiện ngoài phạm vi việc đang làm — ghi lại, chưa sửa.

### A-001 — 2 test `routing.spec.ts` luôn fail trên project "Mobile Chrome"
- **Ngày**: 2026-10-21 (khi sửa trang Khám phá / PayPal)
- **File / dòng**: `frontend/e2e/routing.spec.ts:45` (`getByRole('navigation').getByRole('link').nth(1)`), `:56` (`getByRole('button', { name: 'Switch to Vietnamese' })`)
- **Mô tả**: trên khung Pixel 5 thanh menu và nút đổi ngôn ngữ nằm trong menu hamburger (ẩn) ⇒ click hết 15 s. Fail y hệt trên `d2b05b8` (chưa có thay đổi của lượt này); project `chromium` PASS.
- **Đề xuất**: test mở menu hamburger trước khi bấm khi `isMobile`, hoặc chỉ chạy 2 test này trên project desktop.
- **Trạng thái**: mở
