---
description: Thực hiện một TASK trong docs/fix-plan, có một điểm dừng để xác nhận trước khi sửa code (ví dụ /task 02)
argument-hint: <số TASK, ví dụ 02>
---

Thực hiện **TASK-$ARGUMENTS** trong `docs/fix-plan/`. Làm đúng các giai đoạn dưới đây, theo đúng thứ tự.

## Giai đoạn 1 — Đọc (KHÔNG sửa gì)

1. Tìm file `docs/fix-plan/TASK-$ARGUMENTS-*.md` và đọc **toàn bộ**.
2. Đọc `docs/fix-plan/00-EXECUTION-RULES.md`.
3. Mở `docs/fix-plan/README.md`, xem cột **Phụ thuộc** của TASK-$ARGUMENTS. Mở `docs/fix-plan/PROGRESS.md` và kiểm tra mọi TASK phụ thuộc đã được ghi ✅. Nếu có TASK phụ thuộc chưa xong → **DỪNG**, báo tôi là còn thiếu TASK nào.
4. Chạy `git status`. Nếu working tree không sạch → **DỪNG**, liệt kê file đang thay đổi và hỏi tôi.
5. Với **mỗi** file trong mục "2. File bị ảnh hưởng": đọc file thật, so với mọi đoạn `BEFORE` của TASK.

## Giai đoạn 2 — Báo cáo và CHỜ XÁC NHẬN

Trình bày ngắn gọn:

- Các file sẽ sửa / tạo / xoá.
- Với từng đoạn `BEFORE`: **khớp** hay **không khớp**. Nếu không khớp, trích đúng đoạn code thật và chỉ ra khác ở đâu.
- Bất kỳ điều gì trong TASK mà bạn thấy mơ hồ.

Rồi **dừng lại và chờ tôi trả lời "tiếp tục"**. Không sửa file nào trước khi tôi xác nhận.

## Giai đoạn 3 — Thực hiện (sau khi tôi xác nhận)

1. Tạo branch: `git checkout -b fix/task-$ARGUMENTS-<slug ngắn theo tên TASK>`.
2. Làm **đúng và chỉ** các bước trong mục "3. Các bước thực hiện". Không refactor thêm, không format lại file, không đổi tên biến ngoài phạm vi.
3. Nếu trong lúc làm phát hiện vấn đề khác → ghi vào `docs/fix-plan/FINDINGS.md` theo mẫu, **không tự sửa**.

## Giai đoạn 4 — Kiểm chứng

1. Chạy **từng lệnh** trong mục "6. Kiểm chứng (Verify)". Đổi cú pháp PowerShell sang bash theo bảng trong `AGENTS.md`, nhưng giữ nguyên kết quả kỳ vọng.
2. Chạy `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1`.
3. Lệnh nào FAIL → sửa rồi chạy lại. **Không** nới lỏng assertion, **không** skip test, **không** đổi kết quả kỳ vọng để cho pass.
4. Bước verify nào cần thao tác tay (trình duyệt, DevTools, Docker Desktop) → liệt kê rõ để tôi tự làm; không đánh dấu là PASS khi chưa được làm.

## Giai đoạn 5 — Hoàn tất

Chỉ khi **mọi** lệnh verify tự động đều PASS:

1. `git add` đúng các file của TASK (kiểm tra `git status` — không được có `.env`).
2. Commit với **đúng** message ở mục "7. Commit" của TASK.
3. Thêm một mục vào `docs/fix-plan/PROGRESS.md` theo mẫu trong file đó, có output thật của các lệnh verify.
4. Đổi trạng thái TASK-$ARGUMENTS trong bảng của `docs/fix-plan/README.md` từ ⬜ thành ✅, rồi `git commit --amend --no-edit` để gộp vào cùng commit.
5. **Không push.**

Cuối cùng báo: commit sha, danh sách file đã đổi, kết quả từng lệnh verify, các bước verify thủ công còn chờ tôi, và mục mới trong `FINDINGS.md` (nếu có).
