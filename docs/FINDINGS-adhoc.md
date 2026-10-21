# FINDINGS — việc tự do (không thuộc plan)

Lỗi phát hiện ngoài phạm vi việc đang làm — ghi lại, chưa sửa.

### A-001 — 2 test `routing.spec.ts` luôn fail trên project "Mobile Chrome"
- **Ngày**: 2026-10-21 (khi sửa trang Khám phá / PayPal)
- **File / dòng**: `frontend/e2e/routing.spec.ts:45` (`getByRole('navigation').getByRole('link').nth(1)`), `:56` (`getByRole('button', { name: 'Switch to Vietnamese' })`)
- **Mô tả**: trên khung Pixel 5 thanh menu và nút đổi ngôn ngữ nằm trong menu hamburger (ẩn) ⇒ click hết 15 s. Fail y hệt trên `d2b05b8` (chưa có thay đổi của lượt này); project `chromium` PASS.
- **Đề xuất**: test mở menu hamburger trước khi bấm khi `isMobile`, hoặc chỉ chạy 2 test này trên project desktop.
- **Trạng thái**: ✅ đã sửa (2026-10-21): test mở menu hamburger trước khi bấm khi `isMobile` ⇒ `routing` PASS trên chromium + Mobile Chrome; Mobile Safari còn 1 test, xem A-002.

### A-002 — WebKit: test "đổi trang qua lại không tải lại model 3D" không bấm được nút nào trên trang 3D
- **Ngày**: 2026-10-21
- **File / dòng**: `frontend/e2e/routing.spec.ts:42` — project `webkit` (bấm link menu) và `Mobile Safari` (bấm "Open menu")
- **Mô tả**: Playwright kẹt ở "waiting for element to be visible, enabled and stable" tới hết 15 s, dù nút hiện rõ trên ảnh chụp. Có sẵn trước A-001 (project `webkit` desktop fail y hệt). Nghi WebKit headless vẽ WebGL bằng phần mềm làm `requestAnimationFrame` bị nghẽn nên bước kiểm "stable" không xong. Các test WebKit trên trang không có 3D (vd "đổi ngôn ngữ giữ màn") PASS.
- **Đề xuất**: hoặc tạm dừng vẽ 3D khi `navigator.webdriver` (chỉ môi trường test), hoặc chỉ chạy test này trên Chromium. Không dùng `force: true` (che mất lỗi thật nếu nút bị che).
- **Trạng thái**: mở
