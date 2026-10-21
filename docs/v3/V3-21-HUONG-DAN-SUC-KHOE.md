# V3-21 — Bật trang Sức khoẻ hệ thống (chủ dự án làm)

Trang `/admin/system/health` (chỉ Admin) đọc số đo lưu trong DB. Không cấu hình gì vẫn chạy được: bấm **Đo ngay**, các mục chưa cấu hình hiện "Chưa đo".

## 1. Biến môi trường Cloud Run (backend)
| Biến | Bắt buộc | Ghi chú |
|---|---|---|
| `HEALTH_SNAPSHOT_SECRET` | có (cho job tự động) | chuỗi ngẫu nhiên ≥ 32 ký tự, ví dụ tạo bằng `openssl rand -hex 32`. Trùng với GitHub Secret ở mục 3. |
| `HEALTH_CLOUD_RUN_VCPU` | không (mặc định 1) | số vCPU mỗi instance — để tính % free tier |
| `HEALTH_CLOUD_RUN_MEMORY_GIB` | không (mặc định 0.5) | RAM mỗi instance (GiB) |
| `HEALTH_CLOUD_RUN_MAX_INSTANCES` | không | bằng `--max-instances` của service ⇒ đỏ khi chạm trần (bỏ qua khi = 1: máy đang chạy luôn chạm trần). Hạn mức free tô màu theo mức dự kiến cuối tháng: vàng ≥ 80%, đỏ ≥ 100% |
| `CF_ANALYTICS_TOKEN`, `CF_ACCOUNT_ID`, `CF_ZONE_ID` | không | mục Proxy Cloudflare (xem mục 4) |
| `HEALTH_ALERT_EMAIL` | không | nhận mail cảnh báo; mặc định = `REQUESTS_NOTIFY_EMAIL` |
| `HEALTH_NEON_LIMIT_BYTES`, `HEALTH_EMAIL_DAILY_LIMIT` | không | đổi khi nâng gói Neon / dùng Google Workspace (2000 thư) |

Đặt bằng: `gcloud run services update <service> --region <region> --update-env-vars HEALTH_SNAPSHOT_SECRET=...` (secret nên để trong Secret Manager như các secret khác).

## 2. Quyền đọc Cloud Monitoring
```bash
# Lấy service account Cloud Run đang dùng
gcloud run services describe <service> --region <region> --format='value(spec.template.spec.serviceAccountName)'
# Cấp quyền chỉ đọc metric (miễn phí)
gcloud projects add-iam-policy-binding <project-id> \
  --member="serviceAccount:<service-account-email>" --role="roles/monitoring.viewer"
```

## 3. GitHub Actions
Repo › Settings › Secrets and variables › Actions › **New repository secret** › Name `HEALTH_SNAPSHOT_SECRET`, Value = giá trị ở mục 1. Workflow `.github/workflows/health-snapshot.yml` tự chạy mỗi 10 phút; tab Actions › health-snapshot › **Run workflow** để thử ngay (phải ra HTTP 200).

## 4. Cloudflare (tuỳ chọn)
1. dash.cloudflare.com › My Profile › API Tokens › Create Token › Custom token.
2. Permissions: **Account › Account Analytics › Read** và **Zone › Analytics › Read** (zone `vitale.com.vn`). Không cấp quyền ghi.
3. `CF_ACCOUNT_ID` và `CF_ZONE_ID`: trang Overview của domain, cột phải.
4. Nếu mục Proxy Cloudflare báo "Không đo được: Cloudflare GraphQL: …" ⇒ gửi nguyên câu lỗi cho agent (tên trường GraphQL chưa được thử trên tài khoản thật).

## 5. Kiểm nhanh
- DB chết ⇒ `/health` (công khai) trả 503 — đây là tín hiệu chính (Cloud Run / UptimeRobot nhìn vào đây). Trang admin vẫn mở nhưng chỉ hiện báo lỗi vì phiên đăng nhập nhân viên cũng nằm trong DB; job đo cũng lỗi (không lưu được snapshot) ⇒ GitHub gửi mail "workflow failed" cho chủ repo — bật ở GitHub › Settings › Notifications › Actions.
- Mail cảnh báo: chỉ gửi khi một mục **chuyển** sang đỏ, tối đa 1 mail / 30 phút / mục.
