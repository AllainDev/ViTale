# TASK-P08 — Kiểm tra tổng trang Búp bê

## Chỉ sửa
Lỗi nhỏ phát hiện được trong các file `components/dolls/*`, locales, `globals.css` (phần `/* D10 dolls */`).
Lỗi lớn/ngoài phạm vi → ghi FINDINGS, không sửa.

## Danh sách kiểm (ghi PASS/FAIL từng dòng vào `docs/redesign/dolls/P08-REPORT.md`)
1. 375 / 768 / 1280px, cả EN và VI, cả danh sách và chi tiết: không cuộn ngang, không chữ tràn, không chồng lấn.
2. Không còn class `stone-*`, `amber-*`, `font-mono` trong `components/dolls/` (grep).
3. Không còn chuỗi giá kiểu "k VND" trên trang Búp bê.
4. Bàn phím: Tab đi hết trang chi tiết theo thứ tự hợp lý; gallery ←/→; lightbox Esc; focus luôn nhìn thấy.
5. Screen reader (kiểm bằng accessibility tree Chrome): h1 duy nhất mỗi màn; section có heading; ảnh có alt đúng ngôn ngữ.
6. `prefers-reduced-motion: reduce` (DevTools → Rendering): không animation, nội dung vẫn hiện đủ.
7. Back/Forward trình duyệt: danh sách ↔ chi tiết ↔ liên hệ đúng; reload giữa chừng mở đúng màn.
8. Tắt backend → trang vẫn hiện Nàng Tấm từ fallback; slug lạ khi backend tắt → not-found (không crash).
9. Lighthouse mobile danh sách + chi tiết: Performance, Accessibility (≥90), Best Practices, CLS — ghi số.
10. Mọi mục `[CẦN XÁC NHẬN]` còn lại — liệt kê để chủ dự án điền qua Admin.
11. `npm run lint && npm run build && npx jest`, `dotnet test backend.slnx`, `npx playwright test`, `.\scripts\verify.ps1` — PASS.

## Commit
`chore(dolls): P08 kiểm tra tổng trang Búp bê`

## Dừng lại
Gửi P08-REPORT, chờ xác nhận.
