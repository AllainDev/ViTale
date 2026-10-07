# TASK-V3-21 — Sức khoẻ hệ thống chi tiết (Admin)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 5 |
| Phụ thuộc | V3-04 |
| Effort | H |
| Xử lý | E10 |
| Skill | `backend-patterns`, `deployment-patterns`, `postgres-patterns` |

## 1. Mục tiêu (kiểm được)
Trang **Sức khoẻ hệ thống** (TẠO `/admin/system/health`, thêm vào menu Admin trong `components/admin/adminNav.ts`) trả lời trong 5 giây: **có gì đang lỗi, quá tải, hoặc sắp chạm giới hạn miễn phí?**

| Thành phần | Chỉ số | Nguồn (miễn phí) | Vàng | Đỏ |
|---|---|---|---|---|
| Cloud Run | request, tỉ lệ 4xx/5xx, độ trễ p50/p95/p99, **số instance**, CPU %/RAM %, cold start, thời gian instance tính tiền trong tháng | Cloud Monitoring API (`run.googleapis.com/request_count`, `request_latencies`, `container/instance_count`, `container/cpu/utilizations`, `container/memory/utilizations`, `container/billable_instance_time`, `container/startup_latencies`) | 5xx > 1%, p95 > 800 ms, RAM > 75% | 5xx > 5%, p95 > 2 s, RAM > 90%, instance = max |
| Hạn mức free Cloud Run | request / vCPU-giây / GiB-giây tháng này so với free tier | tính từ metric trên | > 70% | > 90% |
| .NET (instance đang trả lời) | GC heap, thread pool queue, exception/phút | `GC.GetGCMemoryInfo`, `ThreadPool.PendingWorkItemCount` — ghi rõ "chỉ instance này" | queue > 50 | > 200 |
| Neon | độ trễ `SELECT 1`, kết nối đang mở, **dung lượng DB so với giới hạn free**, 5 bảng lớn nhất | SQL `pg_database_size`, `pg_stat_activity`, `pg_total_relation_size` | > 70% | > 90% |
| R2 | dung lượng + số object so với 10 GB free | S3 `ListObjectsV2` (chạy mỗi giờ trong job, cache) | > 70% | > 90% |
| Proxy Cloudflare (V3-04) | request Pages Functions/ngày so với trần Free, tỉ lệ 502/504 | Cloudflare GraphQL Analytics (API token **chỉ đọc**) | > 60% | > 85% |
| Frontend | trang chủ trả 200 + thời gian; **phiên bản đang chạy** (`/version.json` sinh lúc build: commit + thời gian) | fetch từ backend | > 1,5 s | lỗi |
| MiniMax | lỗi 429/5xx, token hôm nay so với `CHAT_GLOBAL_DAILY_TOKENS` | `chat_daily_usage` + log | > 70% | > 90% |
| Email | số mail hôm nay so với ~500/ngày Gmail, gửi lỗi | đếm nội bộ | > 300 | > 450 / lỗi liên tiếp |
| Bảo mật | đăng nhập sai/giờ, 2FA sai, 429, cờ prompt-injection | log/bảng có sẵn | tăng ×5 | ×20 |
| Job nền | lần chạy gần nhất của snapshot/dọn dẹp | bảng `job_runs` | trễ 2 chu kỳ | lỗi liên tiếp |
Giới hạn free cụ thể: **tra trang chính thức lúc làm**, ghi số + link vào hằng `HEALTH_LIMITS` (1 file), không đoán.

## 2. Hiện trạng
`Admin/SystemController.cs` (`health`, `errors`, `audit`); UI hiện chỉ có `app/admin/system/errors`, `app/admin/system/audit` và một thẻ sức khoẻ nhỏ trong `components/admin/dashboard/AdminDashboard.tsx` (gọi `lib/adminReports.ts` → `health()`); `HealthController.cs` (đã thu gọn ở V3-03). Cloud Run tắt về 0 instance ⇒ không có cron trong process.

## 3. Phạm vi file
`SystemController.cs` + TẠO `Infrastructure/Services/Health/*` (mỗi nguồn 1 class nhỏ, cùng interface), TẠO bảng `health_snapshots` (giữ 7 ngày) + `job_runs` + migration, TẠO `POST /api/v1/internal/health/snapshot` (header `X-Health-Secret` = `HEALTH_SNAPSHOT_SECRET`, so sánh thời gian hằng), TẠO `.github/workflows/health-snapshot.yml` (cron `*/10 * * * *`, gọi `https://vitale.com.vn/api/v1/internal/health/snapshot` qua proxy V3-04, secret lấy từ GitHub Secrets), frontend TẠO `app/admin/system/health/page.tsx` + `components/admin/system/*`, SỬA `components/admin/adminNav.ts`, `lib/adminReports.ts`, thẻ tóm tắt ở `AdminDashboard.tsx` (link sang trang mới), TẠO `frontend/scripts/write-version.mjs` (chạy trước `next build`, ghi `public/version.json`) + sửa script `build` trong `package.json`. Thêm package backend `Google.Cloud.Monitoring.V3` CHỈ khi không gọi được REST bằng `HttpClient` + token metadata server đơn giản — ưu tiên REST, ghi lý do.

## 4. Các bước chính
1. Job snapshot (gọi từ GitHub Actions): đo các nguồn nặng (Monitoring, R2, Neon size, Cloudflare), lưu `health_snapshots`, ghi `job_runs`, chuyển sang đỏ ⇒ 1 email Admin (tối đa 1 mail/30 phút/mục).
2. Trang admin chỉ đọc snapshot mới nhất + 24 h gần nhất (sparkline) ⇒ mở trang không tốn thêm truy vấn ra ngoài. Mục đỏ/vàng lên đầu, "cập nhật lúc …", tự làm mới 60 s khi tab đang mở.
3. Đọc Cloud Monitoring bằng service account của chính Cloud Run (token từ metadata server), quyền `roles/monitoring.viewer`.
4. Ghi hướng dẫn chủ dự án: lệnh `gcloud projects add-iam-policy-binding … --role=roles/monitoring.viewer`, tạo Cloudflare API token chỉ đọc Analytics, thêm GitHub Secrets.

## 5. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| Unit: phân loại ngưỡng, tính % free tier từ metric mẫu (mock HTTP) | PASS |
| Local: DB sai connection string | thẻ Neon đỏ, `/health` 503, trang admin vẫn mở |
| Manager / khách gọi API health admin | 403 / 401 |
| Gọi `/api/v1/internal/health/snapshot` thiếu secret | 401 |
| build + test | PASS |

## 6. Commit
`feat(system): V3-21 sức khoẻ hệ thống: Cloud Run, Neon, R2, proxy, MiniMax, email + snapshot định kỳ`
