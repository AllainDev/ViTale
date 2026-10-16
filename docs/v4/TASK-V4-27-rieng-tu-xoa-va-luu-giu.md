# TASK-V4-27 — Riêng tư: xoá vĩnh viễn tài khoản xoá cả chat / check-in / tem, ẩn liên hệ trong phiếu; tự xoá chat + GPS quá 12 tháng

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 (Dọn dẹp) |
| Phụ thuộc | V4-10 (`MaintenanceCleanupService` chạy qua snapshot), V4-21 (`/privacy` đã có mục thanh toán) |
| Effort | M |
| Xử lý | Riêng tư (quyết định Q9: giữ chat/GPS 12 tháng; xoá tài khoản xoá cả tem) |
| Skill | `security-review`, `postgres-patterns`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
1. Admin "Xoá vĩnh viễn" (anonymize) 1 tài khoản ⇒ với **mọi traveler** liên kết tài khoản đó: xoá `chat_sessions` + `chat_messages`, `checkin_records`, tem (`user_stamps`), huy hiệu (`user_badges`), `xp_transactions`, `user_gamification_profiles`; phiếu yêu cầu (`customer_requests`) của tài khoản: `Name` ⇒ `"(đã xoá)"`, `Email` ⇒ email ẩn danh như tài khoản, `Phone` ⇒ null, `AccountEmail` ⇒ null (giữ nội dung phiếu, mã, trạng thái).
2. **Giữ**: `payment_orders`/`payment_events` (chứng từ tiền), `premium_subscriptions`, `doll_tokens` (xem câu hỏi mục 7), `staff_audit_logs`.
3. Job dọn (12 giờ/lần qua snapshot): xoá `chat_messages` có `created_at` > 12 tháng và `chat_sessions` không còn tin nhắn nào và cũ hơn 12 tháng; `checkin_records` cũ hơn 12 tháng ⇒ `latitude = 0`, `longitude = 0`, `accuracy = null` (quy ước sẵn có: `CheckinRecordRepository` coi `0,0` là "không có GPS") — **giữ** bản ghi check-in (tem, XP không đổi).
4. `/privacy` EN/VI ghi rõ 2 thời hạn trên và việc xoá tài khoản xoá gì / giữ gì.

## 2. Hiện trạng (đã xác minh 15/10)
- `Admin/UsersController.cs` ~dòng 278–292 `Anonymize`: yêu cầu đã xoá mềm + gõ `XOA VINH VIEN`; gọi `acc.Anonymize(now)` (chỉ trường của tài khoản: email ⇒ `deleted-{Id:N}@anonymized.invalid`, xoá token…), xoá ảnh đại diện R2, thu hồi phiên, ghi audit. **Không** đụng dữ liệu của traveler.
- `CustomerRequest`: `Name`, `Email`, `Phone`, `AccountEmail`, `TravelerId`, `Message`… (`Domain/Entities/CustomerRequest.cs`).
- `CheckinRecord`: `Latitude`, `Longitude` (double, not null), `Accuracy` (null được), `CreatedAt`; `CheckinRecordRepository.cs:43` lọc `Latitude != 0 && Longitude != 0`.
- `ChatSession(TravelerId)`, `ChatMessage(SessionId, CreatedAt)`.
- Bảng liên quan gamification: `UserStamps`, `UserBadges`, `XpTransactions`, `UserGamificationProfiles` (`ApplicationDbContext` DbSet).
- `frontend/src/app/privacy/page.tsx`: 4 mục (thu thập, mục đích, quyền, liên hệ) + mục thanh toán của V4-21.

## 3. Phạm vi file
`Admin/UsersController.cs` (gọi dịch vụ mới), TẠO `backend/Infrastructure/Services/AccountDataEraser.cs` (+ DI), `MaintenanceCleanupService.cs`, `frontend/src/app/privacy/page.tsx`, TẠO `backend/WebApi.IntegrationTests/AccountErasureTests.cs`, `docs/v4/PROGRESS.md`.

## 4. Các bước
0. **Bước 0 — báo cáo (DỪNG chờ duyệt)**: liệt kê mọi bảng có cột tham chiếu traveler/tài khoản (dùng lại truy vấn `pg_constraint` của V4-06 cho `travelers` **và** `passport_accounts`, cộng các cột không có FK như `customer_requests.traveler_id`, `account_email`), đánh dấu từng bảng: **Xoá** / **Ẩn** / **Giữ** theo mục 1–2. Bảng nào không thuộc danh sách mục 1–2 ⇒ đề xuất + hỏi.
1. **`AccountDataEraser.EraseAsync(Guid accountId, CancellationToken)`** trong 1 transaction, SQL viết tường minh từng bảng (theo bảng đã duyệt ở bước 0), traveler = `SELECT id FROM travelers WHERE linked_account_id = @acc`. Thứ tự xoá con trước cha (tin nhắn ⇒ phiên; tem/huy hiệu/XP ⇒ hồ sơ gamification ⇒ check-in). Phiếu: `UPDATE customer_requests SET name='(đã xoá)', email=@anonEmail, phone=NULL, account_email=NULL WHERE traveler_id IN (…) OR lower(email) = @oldEmail OR lower(account_email) = @oldEmail` (`@oldEmail` lấy **trước** khi `acc.Anonymize`).
2. `UsersController.Anonymize`: đọc email cũ ⇒ `EraseAsync` ⇒ `acc.Anonymize` ⇒ lưu ⇒ phần còn lại như cũ. Audit summary ghi số dòng mỗi loại (không ghi email).
3. **Dọn 12 tháng** trong `MaintenanceCleanupService.RunOnceAsync` (thêm cuối, đếm vào log):
   ```sql
   DELETE FROM chat_messages WHERE created_at < now() - interval '12 months';
   DELETE FROM chat_sessions s WHERE s.created_at < now() - interval '12 months'
     AND NOT EXISTS (SELECT 1 FROM chat_messages m WHERE m.session_id = s.id);
   UPDATE checkin_records SET latitude = 0, longitude = 0, accuracy = NULL
   WHERE created_at < now() - interval '12 months' AND (latitude <> 0 OR longitude <> 0);
   ```
   (Tên cột thật lấy từ `ApplicationDbContext` — sai tên ⇒ sửa theo code, ghi vào báo cáo.)
4. **`/privacy`** EN/VI thêm mục "How long we keep data" / "Thời gian lưu giữ": tin nhắn chat 12 tháng; vị trí GPS lúc check-in 12 tháng (sau đó chỉ giữ địa điểm đã check-in, không giữ toạ độ của bạn); xoá tài khoản ⇒ xoá chat, lịch sử check-in, tem, huy hiệu, điểm; ẩn tên/email/điện thoại trong phiếu yêu cầu; giữ chứng từ thanh toán (mã đơn, số tiền, thời điểm) theo nghĩa vụ kế toán. Cập nhật `updated`.

## 5. Test (`AccountErasureTests.cs`)
1. Tạo tài khoản có: 2 traveler liên kết, chat 3 tin, 2 check-in + tem + XP, 1 phiếu yêu cầu, 1 đơn thanh toán `paid` + gói ⇒ xoá mềm ⇒ anonymize ⇒ chat/check-in/tem/XP/hồ sơ = 0 dòng; phiếu còn, `name = '(đã xoá)'`, `phone` null; đơn + gói còn nguyên.
2. Dữ liệu của tài khoản **khác** không bị đụng.
3. Dọn: tin nhắn 13 tháng ⇒ xoá, 11 tháng ⇒ còn; check-in 13 tháng ⇒ toạ độ 0, tem còn; 11 tháng ⇒ toạ độ giữ.
4. Anonymize chạy lại lần 2 ⇒ không lỗi (đã có `AnonymizedAt` ⇒ trả ngay như cũ).
5. Test `UserAdminTests` hiện có PASS.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~AccountErasure\|FullyQualifiedName~UserAdmin"` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
1. Duyệt bảng Bước 0.
2. **Câu hỏi cần trả lời**: búp bê đã quét QR của tài khoản bị xoá vĩnh viễn — (a) giữ nguyên (mã QR đó không ai quét lại được nữa), hay (b) thu hồi để búp bê thật có thể được quét lại bởi chủ mới? Task này mặc định **(a) giữ nguyên** cho tới khi bạn trả lời.
3. Deploy BE + FE; dọn 12 tháng chạy tự động ở lần đo sức khoẻ kế tiếp.

## 8. Commit
`fix(privacy): V4-27 xoá vĩnh viễn tài khoản xoá cả chat/check-in/tem, tự xoá chat và toạ độ GPS quá 12 tháng`
