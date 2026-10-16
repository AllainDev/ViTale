# TASK-V4-00 — Workflow đo sức khoẻ: gọi thẳng API, 12 giờ/lần

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 (gấp) |
| Phụ thuộc | Chủ dự án làm xong mục G của `00-KIEM-KE-VA-KE-HOACH.md` (đặt `HEALTH_SNAPSHOT_SECRET`) |
| Effort | L |
| Xử lý | N1 |
| Skill | `deployment-patterns` |

## 1. Mục tiêu (kiểm được)
1. Workflow `health-snapshot` gọi `https://api.vitale.com.vn/api/v1/internal/health/snapshot` (địa chỉ có thật) thay vì `vitale.com.vn/api/...` (đang 404).
2. Chạy 2 lần/ngày: cron `17 */12 * * *` (07:17 và 19:17 giờ VN) ⇒ ~60 phút GitHub Actions/tháng, Neon thức thêm ~10 phút/ngày.

## 2. Hiện trạng (đã xác minh 14/10)
- Claude đã sửa sẵn `.github/workflows/health-snapshot.yml` trong working tree (CHƯA commit): chú thích 3 dòng đầu, cron `17 */12 * * *`, URL `https://api.vitale.com.vn/...`. `git diff` chỉ đổi đúng 3 chỗ đó.
- `POST https://api.vitale.com.vn/api/v1/internal/health/snapshot` không kèm header ⇒ `401` (endpoint đã có trên production).
- `HealthSnapshotService` tự gọi dọn dẹp khi lần dọn trước quá 24 giờ ⇒ 2 lần/ngày vẫn đủ.
- Hệ quả đã biết: ô "Job nền" ở trang admin Sức khoẻ báo vàng vì `JobsProbe` còn chờ 10 phút ⇒ sửa ở V4-10.

## 3. Phạm vi file
`.github/workflows/health-snapshot.yml` (chỉ kiểm, đã sửa), `docs/v4/PROGRESS.md`.

## 4. Các bước
1. `git --no-optional-locks diff -- .github/workflows/health-snapshot.yml` — đúng 3 thay đổi như mục 2. Khác ⇒ DỪNG hỏi.
2. File chỉ có ký tự ASCII: `grep -nP '[^\x00-\x7F]' .github/workflows/health-snapshot.yml` ⇒ rỗng.
3. Commit (mục 8).

## 5. Test
Không có test tự động (YAML của GitHub).

## 6. Kiểm chứng
| Bước | Mong đợi |
|---|---|
| Chủ dự án push, vào Actions → health-snapshot → **Run workflow** (nếu đã Disable thì Enable trước) | Xanh trong ~1 phút |
| Đỏ: mở log bước `POST …` | `404` = chưa push; `401` = 2 secret không khớp (làm lại mục G); `timed out` = chạy lại |
| Trang admin → Sức khoẻ hệ thống | Có số liệu mới (ô "Job nền" vàng là bình thường tới V4-10) |

## 7. Việc chủ dự án làm tay
Mục G của `00-KIEM-KE-VA-KE-HOACH.md` (đặt cùng 1 chuỗi bí mật ở Cloud Run và GitHub) → push → Run workflow.

## 8. Commit
`ci(health): V4-00 gọi thẳng api.vitale.com.vn, 12 giờ/lần`
