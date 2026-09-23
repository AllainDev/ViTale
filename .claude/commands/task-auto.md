---
description: Thực hiện một TASK trong docs/fix-plan không cần xác nhận giữa chừng — chỉ dùng cho TASK rủi ro thấp (ví dụ /task-auto 23)
argument-hint: <số TASK, ví dụ 23>
---

Thực hiện **TASK-$ARGUMENTS** trong `docs/fix-plan/` giống hệt quy trình của lệnh `/task`, với **một** khác biệt: bỏ qua "Giai đoạn 2 — chờ xác nhận" và đi thẳng vào thực hiện.

Các điểm dừng sau vẫn **bắt buộc** — gặp là dừng và báo tôi:

- TASK phụ thuộc chưa được ghi ✅ trong `docs/fix-plan/PROGRESS.md`.
- `git status` không sạch trước khi bắt đầu.
- Bất kỳ đoạn `BEFORE` nào **không khớp** với code thật.
- Một lệnh verify vẫn FAIL sau 2 lần sửa.
- TASK yêu cầu thao tác phá huỷ: `docker compose down -v`, xoá thư mục migration, viết lại git history, đổi secret.

Quy trình đầy đủ: đọc TASK + `00-EXECUTION-RULES.md` → kiểm tra phụ thuộc → tạo branch `fix/task-$ARGUMENTS-<slug>` → làm đúng mục 3 → chạy hết mục 6 + `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` → commit với message ở mục 7 → ghi `PROGRESS.md` → cập nhật trạng thái trong `README.md` → **không push**.

Báo cáo cuối: commit sha, file đã đổi, kết quả verify, các bước verify thủ công còn chờ tôi.
