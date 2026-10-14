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
| V4-00 | ✅ đã commit (chưa push) — chủ dự án đặt secret mục G rồi push + Run workflow | `01fbf61` |
| V4-01 | ✅ | xem mục dưới |
| V4-02 … V4-28 | ⬜ chưa làm | — |

## TASK-V4-01 — Đặt lại mật khẩu thu hồi mọi phiên — ✅
- Ngày: 2026-10-15
- Commit: commit `fix(auth): V4-01 …` (hash ghi ở mục task kế tiếp)
- File đã sửa: `backend/WebApi/Controllers/AuthController.cs` (1 dòng `RevokeAllAsync` sau `UpdateAsync`), `backend/WebApi.IntegrationTests/AuthFlowTests.cs` (test `ResetPassword_RevokesAllSessions`)
- Kiểm chứng: test mới khi chưa sửa | FAIL (refresh cũ 200) · `dotnet test --filter AuthFlowTests` | 6/6 PASS · `verify.ps1` | PASS (591+1 backend, 457 jest, 0 tsc)
- Lệch so với task: test sinh token đặt lại bằng `GeneratePasswordResetToken()` trong DB thay vì gọi `forgot-password` — endpoint đó giới hạn 5 lần/10 phút/IP, dùng chung bộ đếm với `LoadHardeningTests` ⇒ 429 khi chạy cả bộ.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy backend như thường.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-00 — Workflow sức khoẻ gọi thẳng API, 12 giờ/lần — ✅ (chờ push)
- Ngày: 2026-10-15
- Commit: `01fbf61`
- File đã sửa: `.github/workflows/health-snapshot.yml` (đã sửa sẵn từ trước, chỉ kiểm)
- Kiểm chứng: `git diff` đúng 3 chỗ (chú thích, cron `17 */12 * * *`, URL `api.vitale.com.vn`) | khớp · `grep -nP '[^\x00-\x7F]'` | rỗng
- Lệch so với task: không
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: mục G `00-KIEM-KE-VA-KE-HOACH.md` (đặt `HEALTH_SNAPSHOT_SECRET` ở Cloud Run + GitHub, kèm `--max-instances=1`) → push → Actions → health-snapshot → Run workflow
- Effort đề xuất cho task kế tiếp: L
