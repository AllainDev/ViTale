# Quy trình làm việc của agent trên repo ViTale

> Nguồn duy nhất cho cách làm mọi việc (có hay không có lệnh `/task`). "Tôi" = chủ dự án.
> `AGENTS.md` mục 0 tóm tắt file này; khi khác nhau, file này thắng.


## Thứ tự ưu tiên (cao → thấp)
1. **Lời dặn của tôi (tham số `/task`, tin nhắn chat).** Nó thắng mọi quy định trong plan (`docs/v2`, `docs/v3`, `docs/fix-plan`…), kể cả phạm vi file, thứ tự task, phụ thuộc, cách commit — trừ các điều cấm an toàn ở mục cuối.
2. `docs/LESSONS.md` — lỗi đã mắc, bắt buộc tránh.
3. `AGENTS.md` — quy ước code, lệnh Windows/Git Bash.
4. Plan mà tôi nhắc tới (tìm file khớp mã task trong `docs/**/TASK-*`). Tôi không nhắc plan nào ⇒ coi là việc tự do, không ép theo plan.

## Bước 1 — Đồng bộ git (luôn làm đầu tiên)
1. Nếu có `.git/index.lock`: làm theo L-001 trong `docs/LESSONS.md`.
2. `git fetch` rồi `git --no-optional-locks status -sb`.
3. Có commit mới trên remote (`git log --oneline HEAD..@{u}` không rỗng) ⇒ TRƯỚC khi pull, xem `git log --oneline HEAD..@{u}` + `git diff --stat HEAD...@{u}`; rồi `git pull --rebase --autostash`. Đọc các thay đổi và **đánh giá ảnh hưởng** tới việc sắp làm và tới plan (task nào đã bị làm/đổi bởi commit mới, hiện trạng trong task còn đúng không). Ghi đánh giá vào báo cáo; cần sửa plan/task cho khớp thì sửa luôn.
4. Pull bị xung đột ⇒ DỪNG, liệt kê file xung đột, hỏi tôi. Không `reset`, không ghi đè.

## Bước 2 — Hiểu việc
1. Đọc `AGENTS.md`, `docs/LESSONS.md`, file task (nếu có) + `README`/`00-DECISIONS`/`01-CONTRACTS` của plan đó.
2. Đọc code thật liên quan. Hiện trạng khác mô tả trong task ⇒ làm theo code thật nếu rõ ràng; mơ hồ ⇒ hỏi tôi.
3. Có điểm không rõ, hoặc việc sẽ đụng production / xoá dữ liệu / đổi secret ⇒ **hỏi tôi trước** (một lần, gom đủ câu hỏi).
4. Task có "Bước 0 — báo cáo" và tôi không dặn bỏ qua ⇒ làm bước 0, gửi báo cáo, chờ tôi.

## Bước 3 — Làm
Làm đúng việc tôi yêu cầu, thay đổi tối thiểu. Gặp lỗi khác ngoài phạm vi ⇒ ghi `FINDINGS.md` của plan (việc tự do: `docs/FINDINGS-adhoc.md`), không tự sửa trừ khi tôi đã dặn.

## Bước 4 — Kiểm chứng
Chạy lệnh kiểm chứng của task (nếu có) + `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1`. FAIL ⇒ sửa tới khi PASS; sau 2 lần sửa vẫn FAIL ⇒ dừng hỏi tôi. Không skip test, không nới assertion. Bước cần thao tác tay ⇒ liệt kê cho tôi, không tự đánh PASS.

## Bước 5 — Tự động commit (khi kiểm chứng PASS)
1. Lặp lại Bước 1.1–1.3 (có commit mới trong lúc làm ⇒ pull + đánh giá lại + chạy lại kiểm chứng).
2. `git add` đúng file của việc này (không `.env*`, không `Claude outputs/`).
3. Commit: author `AllainDev <blablovcl@gmail.com>`, message theo mục "Commit" của task (việc tự do: `<type>(<phạm vi>): <mô tả ngắn tiếng Việt>`). Task chia nhiều commit theo plan ⇒ làm đúng như vậy.
4. Ghi `PROGRESS.md` của plan (việc tự do: không cần). Đưa vào cùng commit.
5. **Không push** trừ khi tôi dặn.

## Bước 6 — Tự rút kinh nghiệm
Trong lúc làm, nếu **chính bạn** làm sai (lệnh sai, đoán sai, phá file, quên bước, phải làm lại) ⇒ thêm/ cập nhật mục trong `docs/LESSONS.md` theo mẫu, commit cùng việc.

## Bước 7 — Báo cáo
Ngắn: commit sha · file đã đổi · kết quả kiểm chứng · đánh giá commit mới (nếu có pull) · việc tôi phải làm tay · câu hỏi cho tôi (nếu có) · bài học mới (nếu có) · đề xuất việc tiếp theo + effort. Rồi DỪNG.

## Điều cấm (lời dặn cũng không vượt qua — muốn làm thì tôi phải nói rõ đúng việc đó)
`git push --force`, viết lại lịch sử, `docker compose down -v`, đọc/in `.env*`, chạy lệnh ghi vào DB production, đổi `DOLL_TOKEN_HMAC_SECRET` / định dạng token QR / link `/scan#t=`.
