# TASK-V3-19 — Thống kê có tác dụng (Manager)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V3-08, V3-13 |
| Effort | H |
| Skill | `backend-patterns`, `postgres-patterns`, `react-patterns` |

## Nguyên tắc
Mỗi số phải trả lời 1 câu hỏi kinh doanh và dẫn tới 1 hành động. Không có hành động ⇒ bỏ.

## 1. Mục tiêu (kiểm được)
| Nhóm | Chỉ số | Trả lời câu hỏi | Hành động |
|---|---|---|---|
| Bán hàng | Mã QR kích hoạt lần đầu theo ngày / búp bê / lô | Búp bê nào thật sự đã bán & mở hộp? | Nhập thêm mẫu bán chạy |
| | **Tỉ lệ kích hoạt theo lô** (đã kích hoạt / đã phát hành) + số ngày trung vị từ tạo lô → kích hoạt | Lô nào nằm kho / thất lạc? | Đối soát kho, đại lý |
| Phễu | Truy cập Trợ lý 3D → bấm câu demo → đăng nhập → mở khoá → chat ≥ 3 lượt | Rơi khách ở bước nào? | Sửa đúng bước |
| Phiếu | Phiếu theo loại/trạng thái; **thời gian phản hồi đầu** (trung vị, % > 24 h); danh sách phiếu quá 24 h chưa nhận | Có bỏ sót khách không? | Xử lý ngay (link thẳng phiếu) |
| Du lịch | Check-in theo tỉnh/điểm; **tỉ lệ check-in bị từ chối + lý do** (`TOO_FAR`, độ chính xác kém…) | Điểm nào đặt sai tọa độ/bán kính? | Sửa ở V3-18 |
| Khách | Ngôn ngữ EN/VI, quốc gia (`CF-IPCountry`/`X-Country` từ proxy V3-04 — không lưu IP), thiết bị | Khách là ai? | Ưu tiên nội dung |
| Chi phí | Câu chat/ngày theo `mode`, token/ngày so với ngân sách (V3-08), số lần cờ prompt-injection | Sắp vượt quota MiniMax không? | Siết giới hạn |
Bỏ khỏi dashboard những số hiện có không thuộc bảng trên (liệt kê trong báo cáo).

## 2. Hiện trạng
`Admin/ReportsController.cs` (`overview`, `export.csv`), `app/admin/dashboard/page.tsx` + `components/admin/dashboard/ManagerDashboard.tsx` (Manager) / `AdminDashboard.tsx` (Admin), `lib/adminReports.ts`, `recharts` đã có. Dữ liệu sẵn: `doll_tokens` + `doll_token_events` + `doll_token_batches`, `requests` (V13), `checkin_records`, `chat_daily_usage` (V3-08), `app_error_logs`.

## 3. Phạm vi file
`ReportsController.cs` + service báo cáo (Application/Infrastructure), TẠO entity/bảng `analytics_events` (`name`, `traveler_id null`, `session_id`, `lang`, `country`, `props jsonb`, `created_at`) + migration + endpoint `POST /api/v1/events` (whitelist tên: `guide_open`, `demo_question`, `login`, `unlock`, `chat_message`, `destination_open`, `checkin_attempt`; rate limit; không PII trong `props`), job dọn `analytics_events` > 90 ngày (chạy cùng snapshot V3-21 hoặc khi khởi động), frontend `lib/analytics.ts` (`navigator.sendBeacon`), trang dashboard + component con, test.

## 4. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| Script seed dữ liệu giả 90 ngày (dev) + các câu SQL đối chiếu ghi trong báo cáo | số trên dashboard khớp SQL |
| Trang thống kê với dữ liệu seed | tải < 1,5 s |
| `POST /api/v1/events` tên lạ | 400 |
| build + test | PASS |

## 5. Commit
`feat(reports): V3-19 thống kê có tác dụng: lô QR, phễu, phiếu quá hạn, check-in, chi phí chat`
