# TASK-V17 — Thống kê kinh doanh (Manager) + sức khoẻ hệ thống, nhật ký lỗi, nhật ký thao tác (Admin)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V13, V15 |
| Effort | M |
| Xử lý | D8, D10 (phần tra cứu) |

## 1. Mục tiêu (kiểm được)
1. `GET /api/v1/admin/reports/overview` + `export.csv` (Manager) đúng contract C.3; số liệu theo khoảng ngày (giờ VN), mặc định 30 ngày gần nhất, tối đa 366 ngày.
2. `GET /api/v1/admin/system/health|errors|errors/{id}|audit` (Admin) đúng C.2.
3. `/admin/dashboard` hiển thị theo role: Manager = bảng số kinh doanh + biểu đồ; Admin = sức khoẻ + lỗi gần đây + thao tác gần đây.
4. Trang `/admin/system/errors` (tra theo mã tra cứu 8 ký tự khách đọc cho) và `/admin/system/audit`.

## 2. Phạm vi file
TẠO: `backend/WebApi/Controllers/Admin/ReportsController.cs`, `SystemController.cs`, `backend/Application/DTOs/Admin/ReportDtos.cs`, `SystemDtos.cs`,
`backend/WebApi.IntegrationTests/ReportsAndSystemTests.cs`,
`frontend/src/lib/adminReports.ts`, `frontend/src/app/admin/system/errors/page.tsx`, `frontend/src/app/admin/system/audit/page.tsx`,
`frontend/src/components/admin/dashboard/ManagerDashboard.tsx`, `AdminDashboard.tsx`, `StatTile.tsx`
SỬA: `frontend/src/app/admin/dashboard/page.tsx` (GHI ĐÈ: chọn component theo role), `adminNav.ts` (thêm `/admin/system/errors` "Nhật ký lỗi" icon `Bug`, `/admin/system/audit` "Nhật ký thao tác" icon `ScrollText`, role Admin)

## 3. Backend
### 3.1 Khoảng thời gian (dùng chung)
`from`/`to` dạng `YYYY-MM-DD` hiểu theo giờ VN; chuyển sang UTC: `fromUtc = from 00:00 VN`, `toUtcExclusive = (to + 1 ngày) 00:00 VN`. Thiếu ⇒ 30 ngày gần nhất tính tới hôm nay. `to < from` hoặc > 366 ngày ⇒ `VALIDATION_ERROR`.
Gom theo ngày VN trong SQL: `(created_at AT TIME ZONE 'Asia/Ho_Chi_Minh')::date` — dùng `FromSqlInterpolated`/`SqlQuery<T>` cho các truy vấn group-by-date (EF không dịch tốt timezone), tham số hoá đầy đủ (KHÔNG ghép chuỗi).
### 3.2 `overview`
- `tokens.generated` = doll_tokens `generated_at` trong khoảng; `tokens.claimed` = `claimed_at` trong khoảng và `revoked_at` null; `claimRate` = claimed/generated (0 khi generated = 0), làm tròn 3 chữ số.
- `claimsByDay` đủ mọi ngày trong khoảng (ngày không có ⇒ 0); `claimsByDoll` top 10.
- `requests.byType`, `byStatus` (tạo trong khoảng); `medianFirstResponseHours` = trung vị (giờ, 1 chữ số) từ `created_at` tới event `status` ĐẦU TIÊN của mỗi phiếu (`percentile_cont(0.5)`); không có ⇒ null.
- `checkins.total`, `byDay`, `topCheckpoints` (top 10, tên EN) từ `checkin_records`.
- `newUsers.total`, `byDay` từ `passport_accounts.created_at` (không tính đã ẩn danh).
`export.csv?dataset=claims|requests|checkins`: claims ⇒ `date,doll,token_last6` (KHÔNG xuất token đầy đủ); requests ⇒ `code,type,status,createdAt,firstResponseAt`; checkins ⇒ `date,checkpoint,count`.
### 3.3 `system`
- `health`: database (`SELECT 1` + thời gian ms), storage (`IStorageService.IsConfigured` + nếu configured thử `GetObjectInfoAsync("healthcheck/.keep")` — null vẫn là OK, chỉ lỗi kết nối mới `degraded`), email (biến SMTP có/không — KHÔNG gửi thử), ai (có `MINIMAX_API_KEY`/`GROQ_API_KEYS` hay không — chỉ báo "configured", không in giá trị), `version` = `Assembly.GetEntryAssembly()?.GetName().Version`, `uptimeSeconds` = từ `Process.GetCurrentProcess().StartTime`, `errorsLast24h` = số dòng `app_error_logs` level Error 24 h. `status = degraded` nếu database lỗi hoặc storage lỗi kết nối.
- `errors`: lọc `traceId` — nhận cả mã 8 ký tự: `trace_id ILIKE '%' || code || '%'` không phân biệt hoa thường (mã 8 ký tự là đoạn đầu phần hex sau `00-`); `source`, `from`, `to`; phân trang; list KHÔNG kèm `stack` (chỉ ở `errors/{id}`).
- `audit`: lọc `staffId`, `action` (tiền tố, vd `user.`), `from`, `to`; phân trang; sắp mới nhất.
## 4. Frontend
### 4.1 Manager dashboard (dùng `recharts` đã có; đọc skill dataviz nếu có — màu: series chính `#B83A72`, phụ `#EFC75E`, lưới `#E7E5E4`)
- Bộ chọn khoảng: 7 ngày / 30 ngày / 90 ngày / Tuỳ chọn (2 ô date).
- Hàng `StatTile`: Mã QR đã tạo · Đã kích hoạt · Tỉ lệ kích hoạt (%) · Phiếu mới · Thời gian phản hồi trung vị (giờ) · Check-in · Người dùng mới. Mỗi tile: số lớn `tabular-nums`, nhãn, KHÔNG mũi tên tăng/giảm giả.
- Biểu đồ đường "Kích hoạt búp bê theo ngày"; cột ngang "Top búp bê"; cột "Phiếu theo trạng thái"; cột "Top điểm check-in".
- Trạng thái rỗng khi không có số liệu: "Chưa có dữ liệu trong khoảng này".
- Nút "Xuất CSV" cho 3 dataset.
### 4.2 Admin dashboard
- Thẻ sức khoẻ: 4 dòng (CSDL, Lưu trữ R2, Email, AI) chấm xanh/vàng/đỏ + thời gian phản hồi DB; version; uptime dạng "3 ngày 4 giờ".
- "Lỗi 24 giờ qua: N" + 10 lỗi mới nhất (thời gian, path, errorCode, mã tra cứu) ⇒ bấm mở trang lỗi.
- 10 thao tác nhân viên mới nhất.
- Tự làm mới 60 s.
### 4.3 `/admin/system/errors`
Ô "Mã tra cứu" lớn ở đầu (placeholder "VD 4F2A9C1B — khách đọc từ màn hình lỗi"), lọc nguồn/ngày; bảng; bấm dòng ⇒ drawer hiện đầy đủ message, stack (`<pre>` cuộn, nút sao chép), path, actor, user agent.
### 4.4 `/admin/system/audit`
Lọc nhân viên (select từ `/admin/staff`), hành động (select nhóm: Đăng nhập `login.`, Người dùng `user.`, Nhân viên `staff.`, Sản phẩm `product.`, Model `model.`, Mã QR `token`, Phiếu `request.`), ngày; bảng: thời gian, nhân viên, hành động (nhãn VI), đối tượng, tóm tắt, IP, thành công/thất bại.
## 5. Test
Integration: `Overview_CountsClaimsInRange` (tạo 3 token, claim 2 ⇒ generated 3, claimed 2, claimRate 0.667); `Overview_FillsEmptyDays` (khoảng 7 ngày ⇒ `claimsByDay` 7 phần tử);
`Overview_InvalidRange_400`; `Errors_FindByShortCode` (ghi 1 log trace `00-abcdef1234…` ⇒ tìm `ABCDEF12` ra đúng); `Health_NoSecretsInBody` (body không chứa giá trị env); `Manager_CannotSeeSystem`, `Admin_CannotSeeReports`.
## 6. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| backend build + test; frontend tsc/lint/test/build | PASS |
| Khách gặp lỗi 500 (tắt DB tạm), đọc mã 8 ký tự ⇒ Admin nhập ở Nhật ký lỗi | ra đúng lỗi kèm stack |
## 7. Commit
`feat(admin): V17 thống kê kinh doanh cho Manager, sức khoẻ hệ thống và nhật ký lỗi/thao tác cho Admin`
