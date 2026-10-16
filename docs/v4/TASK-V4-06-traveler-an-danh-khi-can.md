# TASK-V4-06 — Chỉ tạo traveler ẩn danh khi thật sự cần + dọn traveler rác

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V4-02 (Callback dùng traveler hiện tại) |
| Effort | M |
| Xử lý | S3, P1 (một phần), N4 cũ (middleware đứng trước rate limiter) |
| Skill | `backend-patterns`, `postgres-patterns`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
1. Request **không có** cookie `vitale_session` và **không có** JWT tới endpoint **không cần** traveler (vd `GET /api/v1/collections`, `/destinations/*`, `/partners`, 404, 429) ⇒ **không** `INSERT travelers`, **không** `Set-Cookie`.
2. Endpoint cần traveler (check-in ẩn danh, `gamification/*`, `quota/*`, đăng ký, OAuth callback…) vẫn chạy: lần đầu tạo traveler ẩn danh + đặt cookie như cũ.
3. Job dọn: xoá traveler ẩn danh > 30 ngày **không có dữ liệu** ở bất kỳ bảng nào tham chiếu nó.
4. `GET /api/v1/collections` không cookie ⇒ header `Cache-Control: public, max-age=60` (không còn `private`).

## 2. Hiện trạng (đã xác minh)
- `backend/WebApi/Middleware/AnonymousIdentityMiddleware.cs`: không JWT + không cookie hợp lệ ⇒ `Traveler.CreateAnonymous` + `travelerRepo.CreateAsync` + `Append("vitale_session", …)` cho **mọi** path trừ `/health`, `/swagger`. Cookie trỏ traveler không ẩn danh ⇒ coi như không có. Gắn `context.Items["CurrentTraveler"]`. Ghi cookie: domain từ `COOKIE_DOMAIN` (thiếu ⇒ `localhost` ⇒ `Secure=false`, `SameSite=Lax`, không `Domain`), `MaxAge` 30 ngày, `HttpOnly`, `Path=/`.
- `backend/WebApi/Program.cs` ~dòng 721–725: `UseMiddleware<AnonymousIdentityMiddleware>()` **trước** `UseAuthentication()` và `UseRateLimiter()` ⇒ request bị 429/404 cũng tạo traveler. Rate limiter đọc `ctx.Items["CurrentTraveler"]` nhưng chỉ dùng khi `IsRegistered`, còn lại theo IP.
- `backend/WebApi/Controllers/BaseController.cs`: `CurrentTraveler` = traveler từ claim `tid` (JWT) hoặc `Items["CurrentTraveler"]`, không có ⇒ `UnauthorizedException`. `TryGetTraveler()` bắt exception trả null. `GetCurrentTravelerAsync()` bọc `CurrentTraveler`.
- Nơi đọc thẳng `Items["CurrentTraveler"]`: `AuthController.Login` (~dòng 387, 398 — xử lý null bằng cách tự tạo traveler), `ExceptionHandlingMiddleware.ResolveActor` (chỉ để log), `Program.cs` rate limiter.
- Endpoint dùng traveler ẩn danh: `GamificationController` (`checkin`, `status`, `all-checkpoints`, `checkpoints/nearby`), `QuotaController`, `AuthController.Register`/`Callback`, `ChatController` (qua `TryGetTraveler`).
- `backend/Infrastructure/Services/MaintenanceCleanupService.cs` `RunOnceAsync`: dọn log, refresh token, staff session, claim failure, analytics — **không** dọn traveler.
- Nhiều FK tới `travelers` là `OnDelete(Cascade)` (vd `checkin_records`, `chat_sessions`, `refresh_tokens`, `chat_quota_usage`, `premium_subscriptions`) ⇒ xoá nhầm traveler là mất dữ liệu.

## 3. Phạm vi file
`backend/WebApi/Middleware/AnonymousIdentityMiddleware.cs`, `backend/WebApi/Controllers/BaseController.cs`, `backend/Infrastructure/Services/MaintenanceCleanupService.cs`, TẠO `backend/WebApi.IntegrationTests/AnonymousTravelerTests.cs`, `docs/v4/PROGRESS.md`.

## 4. Các bước
0. **Bước 0 — báo cáo (DỪNG chờ duyệt)**: trên DB dev (`docker exec -it vitale_db psql -U postgres -d vitale_db`) chạy
   ```sql
   SELECT c.conrelid::regclass AS bang, a.attname AS cot, c.confdeltype AS khi_xoa
   FROM pg_constraint c JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = ANY (c.conkey)
   WHERE c.contype = 'f' AND c.confrelid = 'travelers'::regclass ORDER BY 1;
   ```
   và tìm thêm cột chứa traveler **không có FK**: `grep -rn "traveler_id\|TravelerId" backend/Infrastructure/Persistence/ApplicationDbContext.cs`. Gửi danh sách (bảng, cột, có FK hay không) trong báo cáo.
1. **Tách hàm ghi cookie**: `internal static void WriteSessionCookie(HttpContext ctx, Guid travelerId)` trong `AnonymousIdentityMiddleware` (chép đúng logic `CookieOptions` hiện tại — V4-08 mới đổi `Secure`).
2. **Middleware**: giữ phần dọn header `Bearer null`, đọc cookie, kiểm traveler ẩn danh. Có traveler hợp lệ ⇒ `Items["CurrentTraveler"] = traveler` + làm mới cookie (như cũ). **Bỏ** nhánh tạo traveler mới. Không có ⇒ không làm gì.
3. **BaseController.CurrentTraveler**: thứ tự: (a) claim `tid` như cũ; (b) `Items["CurrentTraveler"]`; (c) request **không gửi kèm JWT nào** — không header `Authorization: Bearer …` và không cookie `vitale_jwt` (đúng điều kiện `hasJwt` của middleware hiện tại). **Bắt buộc giữ điều kiện này**: JWT hết hạn/sai phải tiếp tục ra 401 để FE tự gọi `/auth/refresh`, không được biến thành khách ẩn danh ⇒ tạo `Traveler.CreateAnonymous(random.GenerateAnonymousId())` qua `ITravelerRepository.CreateAsync` (lấy `ISecureRandomService` + repo từ `HttpContext.RequestServices`), gọi `WriteSessionCookie`, gán `Items`, trả về; (d) còn lại ⇒ `UnauthorizedException` như cũ. Dùng `.GetAwaiter().GetResult()` giống code hiện có (V4-23 sẽ chuyển sang async thật — không làm ở đây).
4. **TryGetTraveler()**: **không** tạo mới — chỉ (a) và (b); trả null nếu không có (chat khách vẫn chạy `guest_demo`).
5. **Dọn traveler** trong `MaintenanceCleanupService.RunOnceAsync` (thêm sau các bước dọn hiện có, đếm vào log):
   ```sql
   DELETE FROM travelers t
   WHERE t.is_anonymous AND t.linked_account_id IS NULL
     AND t.created_at < now() - interval '30 days'
     AND NOT EXISTS (SELECT 1 FROM <bảng 1> x WHERE x.<cột> = t.id)
     AND NOT EXISTS (...)   -- MỘT dòng cho MỖI bảng/cột ở báo cáo bước 0, kể cả bảng không có FK
   ```
   Dùng `ExecuteSqlRawAsync` với danh sách bảng/cột viết cố định trong code (không sinh động lúc chạy), mỗi bảng 1 dòng có chú thích.
6. Không đổi thứ tự middleware trong `Program.cs` (middleware giờ chỉ đọc nên đứng trước rate limiter không còn tạo rác).

## 5. Test (`AnonymousTravelerTests.cs`)
1. 2 lần `GET /api/v1/collections` không cookie ⇒ không có `Set-Cookie: vitale_session`, `count(travelers)` không đổi, `Cache-Control` chứa `public`.
2. `GET /api/v1/khong-ton-tai` không cookie ⇒ không tạo traveler.
3. `GET /api/v1/gamification/status` không cookie ⇒ 200, có `Set-Cookie: vitale_session`, tạo đúng 1 traveler; gọi lại với cookie đó ⇒ không tạo thêm.
4. `POST /api/v1/gamification/checkin` ẩn danh (dữ liệu mẫu theo test check-in hiện có) vẫn chạy.
5. Đăng ký từ phiên ẩn danh (có cookie) ⇒ traveler đó được liên kết tài khoản như cũ.
5b. `GET /api/v1/gamification/status` với cookie `vitale_jwt` hết hạn, không `vitale_session` ⇒ **401**, không tạo traveler.
6. Dọn: traveler ẩn danh 31 ngày không dữ liệu ⇒ bị xoá; traveler 31 ngày có 1 `checkin_records` ⇒ còn; traveler 10 ngày ⇒ còn; traveler đã liên kết tài khoản ⇒ còn.
7. Chạy lại toàn bộ test hiện có. Test nào giả định "mọi request đều nhận cookie" ⇒ DỪNG, ghi FINDINGS, hỏi (không nới assertion).

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx` | PASS |
| `scripts/verify.ps1` | PASS |
| Sau deploy: `curl -sI https://api.vitale.com.vn/api/v1/collections` | Không có `set-cookie`, `cache-control: public, max-age=60` |

## 7. Việc chủ dự án làm tay
1. Deploy BE.
2. Neon → Branches → tạo nhánh sao lưu.
3. Đếm trước: `select count(*) from travelers where is_anonymous and linked_account_id is null and created_at < now() - interval '30 days';`
4. Dọn chạy tự động ở lần đo sức khoẻ kế tiếp (12 giờ/lần, khi lần dọn trước > 24 giờ). Muốn chạy ngay: Actions → health-snapshot → Run workflow. Đếm lại, báo số dòng đã xoá.

## 8. Commit
`fix(api): V4-06 chỉ tạo traveler ẩn danh khi cần, dọn traveler ẩn danh rỗng quá 30 ngày`
