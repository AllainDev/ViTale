# PROGRESS — v4

## Mẫu (thêm một mục cho mỗi task, mới nhất ở TRÊN)
```markdown
## TASK-V4-xx — <tên> — ✅ / ⏸️ / ❌
- Ngày:
- Commit: <hash> (nhiều commit thì ghi đủ)
- File đã sửa / tạo / xoá:
- Kiểm chứng: (bảng lệnh | kết quả thật)
- Lệch so với task + lý do:
- FINDINGS mới:
- Việc chủ dự án phải làm tay:
- Effort đề xuất cho task kế tiếp:
```

| Task | Trạng thái | Commit |
|---|---|---|
| V4-00 | ✅ đã commit (chưa push) — chủ dự án đặt secret mục G rồi push + Run workflow | xem mục dưới |
| V4-01 … V4-28 | ⬜ chưa làm | — |

## TASK-V4-00 — Workflow sức khoẻ gọi thẳng API, 12 giờ/lần — ✅ (chờ push)
- Ngày: 2026-10-15
- Commit: commit `ci(health): V4-00 …` (hash ghi ở mục V4-01)
- File đã sửa: `.github/workflows/health-snapshot.yml` (đã sửa sẵn từ trước, chỉ kiểm)
- Kiểm chứng: `git diff` đúng 3 chỗ (chú thích, cron `17 */12 * * *`, URL `api.vitale.com.vn`) | khớp · `grep -nP '[^\x00-\x7F]'` | rỗng
- Lệch so với task: không
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: mục G `00-KIEM-KE-VA-KE-HOACH.md` (đặt `HEALTH_SNAPSHOT_SECRET` ở Cloud Run + GitHub, kèm `--max-instances=1`) → push → Actions → health-snapshot → Run workflow
- Effort đề xuất cho task kế tiếp: L
