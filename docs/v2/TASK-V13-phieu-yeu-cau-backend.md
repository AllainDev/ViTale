# TASK-V13 — Backend: phiếu yêu cầu theo loại (Đặt hàng / Hỏi sản phẩm / Hỗ trợ tài khoản / Khác)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V05 |
| Effort | H |
| Xử lý | D7, Dolls F2, F3 |

## 1. Mục tiêu (kiểm được)
1. Bảng `customer_requests`, `customer_request_events` đúng 01-CONTRACTS B.10–B.11.
2. `POST /api/v1/requests` (công khai) kiểm dữ liệu THEO LOẠI, chống bot (honeypot + rate limit), sinh mã `VT-XXXXXX`, gửi email xác nhận cho khách theo ngôn ngữ + email báo cho hộp thư ViTale.
3. API nhân viên `/api/v1/admin/requests` (C.3): mỗi role chỉ thấy loại của hàng đợi mình (AccountSupport → Admin; còn lại → Manager); xem phiếu sai hàng đợi ⇒ 404.
4. Luồng trạng thái đúng bảng D7; sai luồng ⇒ 409 `REQUEST_INVALID_TRANSITION`; mọi thay đổi ghi event + audit.

## 2. Phạm vi file
TẠO
- `backend/Domain/Enums/RequestType.cs`, `RequestStatus.cs`
- `backend/Domain/Entities/CustomerRequest.cs`, `CustomerRequestEvent.cs`
- `backend/Application/DTOs/Requests/RequestDtos.cs`
- `backend/WebApi/Controllers/RequestsController.cs` (công khai), `backend/WebApi/Controllers/Admin/AdminRequestsController.cs`
- `backend/Infrastructure/Templates/Emails/RequestReceived.en.html`, `RequestReceived.vi.html`, `RequestStaffNotify.html`
- `backend/Domain.Tests/Entities/CustomerRequestTests.cs`, `backend/WebApi.IntegrationTests/RequestsTests.cs`
- Migration `CustomerRequests`
SỬA
- `ApplicationDbContext.cs`, `Program.cs` (rate limit), `IEmailService.cs` + `SmtpEmailService.cs` (2 hàm mới), mọi fake `IEmailService` trong test
- `backend/Infrastructure/Infrastructure.csproj` CHỈ nếu template email cần `CopyToOutputDirectory` (xem cách 3 template cũ được copy — làm giống)
- `.env.example` (`REQUESTS_NOTIFY_EMAIL=vitale.vietnam@gmail.com`)

## 3. Domain

### 3.1 Enum
```csharp
public enum RequestType { Order, ProductQuestion, AccountSupport, Other }
public enum RequestStatus { New, Contacted, Confirmed, Paid, Delivered, Cancelled, InProgress, Answered, Resolved, Closed }
```

### 3.2 `CustomerRequest`
Thuộc tính khớp B.10 (`Type`, `Status` là enum, lưu chuỗi). Factory:
```csharp
public static CustomerRequest Create(string code, RequestType type, string name, string email, string? phone, string contactChannel,
    string language, string message, Guid? productId, int? quantity, string? deliveryPlace, DateOnly? desiredDate,
    string? accountEmail, Guid? travelerId)
```
Kiểm trong factory (ném `ArgumentException` với `paramName` = tên trường camelCase, controller chuyển thành `VALIDATION_ERROR` + `details.field`):
- `name` 1–100 sau trim; `email` ≤ 254 có `@`; `phone` ≤ 32 hoặc null; `contactChannel ∈ {email, phone, whatsapp, zalo}` và nếu ≠ email thì `phone` bắt buộc; `language ∈ {en, vi}`; `message` 10–4.000.
- `Order`: `quantity` 1–50 bắt buộc; `deliveryPlace` 5–300 bắt buộc; `desiredDate` nếu có phải ≥ hôm nay theo giờ VN (truyền `todayVn` vào factory để test được: thêm tham số `DateOnly todayVn`); `productId` bắt buộc.
- `AccountSupport`: `accountEmail` bắt buộc (mặc định = `email` nếu khách để trống — controller xử lý trước khi gọi).
- `ProductQuestion`/`Other`: các trường Order phải null (bỏ qua nếu gửi).
- `Status = New`, `CreatedAt = UpdatedAt = now`, `Id` v7, email lowercase.
Trạng thái:
```csharp
private static readonly Dictionary<RequestType, Dictionary<RequestStatus, RequestStatus[]>> Flow = new()
{
    [RequestType.Order] = new()
    {
        [RequestStatus.New]       = [RequestStatus.Contacted, RequestStatus.Cancelled],
        [RequestStatus.Contacted] = [RequestStatus.Confirmed, RequestStatus.Cancelled],
        [RequestStatus.Confirmed] = [RequestStatus.Paid, RequestStatus.Cancelled],
        [RequestStatus.Paid]      = [RequestStatus.Delivered, RequestStatus.Cancelled],
    },
    [RequestType.ProductQuestion] = Qa(),
    [RequestType.Other] = Qa(),
    [RequestType.AccountSupport] = new()
    {
        [RequestStatus.New]        = [RequestStatus.InProgress],
        [RequestStatus.InProgress] = [RequestStatus.Resolved],
        [RequestStatus.Resolved]   = [RequestStatus.Closed, RequestStatus.InProgress],
    },
};
private static Dictionary<RequestStatus, RequestStatus[]> Qa() => new()
{
    [RequestStatus.New]        = [RequestStatus.InProgress],
    [RequestStatus.InProgress] = [RequestStatus.Answered],
    [RequestStatus.Answered]   = [RequestStatus.Closed, RequestStatus.InProgress],
};
public IReadOnlyList<RequestStatus> AllowedNext() => Flow[Type].TryGetValue(Status, out var n) ? n : [];
public static bool IsFinal(RequestStatus s) => s is RequestStatus.Delivered or RequestStatus.Cancelled or RequestStatus.Closed;
public StaffRole Queue => Type == RequestType.AccountSupport ? StaffRole.Admin : StaffRole.Manager;

public CustomerRequestEvent ChangeStatus(RequestStatus to, Guid staffId, string? note, DateTime nowUtc)
// to ∉ AllowedNext() ⇒ throw InvalidOperationException("transition");  cập nhật Status, UpdatedAt; IsFinal(to) ⇒ ClosedAt = now
// trả event kind "status" (from, to, body = note cắt 4000)
public CustomerRequestEvent Assign(Guid? staffId, Guid byStaffId, DateTime nowUtc)  // event "assigned", body = staffId?.ToString() ?? "unassigned"
public CustomerRequestEvent AddNote(string body, Guid staffId, DateTime nowUtc)     // body 1–4000
```
`CustomerRequestEvent.Create(requestId, staffId, kind, from, to, body)`.

### 3.3 Sinh mã
`static string NewCode()` trong controller công khai: `"VT-"` + 6 ký tự từ `"0123456789ABCDEFGHJKMNPQRSTVWXYZ"` bằng `RandomNumberGenerator.GetInt32`. Lưu; gặp `ConflictException`/unique violation ⇒ thử lại tối đa 5 lần.

## 4. API

### 4.1 Công khai — `RequestsController` `[Route("api/v1/requests")]`
`POST` body đúng mẫu contract D. Các bước:
1. `website` (honeypot) khác rỗng ⇒ log Information "honeypot hit" ⇒ trả `201 { code = "VT-" + 6 ký tự ngẫu nhiên }` KHÔNG lưu, KHÔNG gửi mail.
2. Parse `type` (không phân biệt hoa thường) — sai ⇒ `VALIDATION_ERROR` field `type`.
3. `productSlug` (Order/ProductQuestion) ⇒ tìm product chưa xoá theo slug; Order mà không thấy ⇒ `VALIDATION_ERROR` field `productSlug`.
4. Lấy traveler hiện tại nếu đã đăng nhập (đọc `tid` claim / `HttpContext.Items["CurrentTraveler"]`, KHÔNG bắt buộc).
5. `CustomerRequest.Create(...)` trong try/catch `ArgumentException` ⇒ `AppException("VALIDATION_ERROR", 400, "Invalid request.", new { field = ex.ParamName })`.
6. Lưu + event `created`.
7. Gửi mail (KHÔNG chặn response nếu lỗi — `try/catch` log Warning): khách `SendRequestReceivedAsync(email, name, code, language, type)`; ViTale `SendStaffRequestNotificationAsync(code, type, name, email, messagePreview200)`; nếu gửi khách OK ⇒ event `email`.
8. `return StatusCode(201, new { code })`.
Rate limit (Program.cs): `("/api/v1/requests", true, 5, 600),` — 5 phiếu / 10 phút / IP.

### 4.2 Nhân viên — `AdminRequestsController : StaffControllerBase`, `[Route("api/v1/admin/requests")]` (policy AnyStaff của base)
- Hàm `IQueryable<CustomerRequest> Visible()` = lọc theo role hiện tại: `User.IsInRole("Admin")` ⇒ `Type == AccountSupport`; ngược lại `Type != AccountSupport`.
- `GET` lọc `type` (phải thuộc hàng đợi, không thì trả rỗng), `status`, `assignee` (`me` | `unassigned` | `any`), `search` (code/name/email chứa, không phân biệt hoa thường), phân trang (≤ 100). `counts` = đếm theo status trên `Visible()` cùng bộ lọc type. Sắp: `New` trước, rồi `CreatedAt` giảm dần.
- `RequestListItem` = `{ id, code, type, status, name, email, productName, quantity, assigneeName, createdAt, updatedAt, ageHours }`.
- `GET {id}` (ngoài `Visible()` ⇒ `NOT_FOUND`) ⇒ `RequestDetail` = list item + `{ phone, contactChannel, language, message, deliveryPlace, desiredDate, accountEmail, travelerId, events: [{ kind, fromStatus, toStatus, body, staffName, createdAt }], allowedNextStatuses: [...] }`.
  Với `AccountSupport` và người gửi có tài khoản: thêm `accountUserId` (Admin bấm sang trang người dùng — V16).
- `POST {id}/assign { staffId }`: `staffId` khác null phải là nhân viên active CÙNG role với hàng đợi (`r.Queue`) ⇒ không thì `VALIDATION_ERROR`. Audit `request.assigned`.
- `POST {id}/status { status, note }`: parse enum; `InvalidOperationException` ⇒ `AppException("REQUEST_INVALID_TRANSITION", 409, …, new { allowed = r.AllowedNext() })`. Chưa ai nhận ⇒ tự gán người đổi trạng thái. Audit `request.status`.
- `POST {id}/notes { body }`: audit `request.note` (summary KHÔNG chứa nội dung note).
- Mọi phản hồi đổi trạng thái/nhận/ghi chú trả `RequestDetail` mới.

## 5. Email
- `RequestReceived.{en|vi}.html`: lời cảm ơn, mã phiếu `{{Code}}` nổi bật, loại phiếu (dịch), "Chúng mình sẽ liên hệ trong 24 giờ qua {{Channel}}", chữ ký ViTale + `vitale.vietnam@gmail.com`. Màu: tiêu đề `#B83A72`, nền `#F5F3EF`. Inline CSS (email client).
- `RequestStaffNotify.html`: "Phiếu mới {{Code}} — {{Type}}", tên, email, trích 200 ký tự, link `{{AdminUrl}}/admin/requests?code={{Code}}` (`AdminUrl` = `FrontendUrl`).
- **BẮT BUỘC** `System.Net.WebUtility.HtmlEncode` mọi giá trị do khách nhập trước khi `Replace` vào template (chống chèn HTML vào email).
- Tiêu đề email: EN "We've received your request {code}" · VI "ViTale đã nhận yêu cầu {code}" · nội bộ "[ViTale] Phiếu mới {code} ({type})".

## 6. Test
Domain `CustomerRequestTests`: bảng chuyển trạng thái đầy đủ (mỗi loại: mọi cặp hợp lệ OK, ít nhất 3 cặp sai ném), `IsFinal` ⇒ `ClosedAt` có giá trị, Order thiếu quantity ⇒ ném với `ParamName == "quantity"`, desiredDate hôm qua ⇒ ném, channel whatsapp thiếu phone ⇒ ném.
Integration `RequestsTests` (fake email đếm số lần gửi — dùng fake có sẵn trong factory nếu có, nếu không thêm `ConfigureTestServices` thay `IEmailService`):
1. `Create_Order_Ok` ⇒ 201 code `^VT-[0-9A-HJKMNP-TV-Z]{6}$`, DB có phiếu + event created, fake email nhận 2 mail.
2. `Create_Order_MissingQuantity` ⇒ 400 `details.field = "quantity"`.
3. `Honeypot` ⇒ 201, DB KHÔNG có phiếu.
4. `RateLimit` ⇒ lần thứ 6 trong 10 phút 429 (chạy CUỐI file hoặc dùng IP khác không được ⇒ đánh dấu test này `[Trait("slow","true")]` và vẫn chạy).
5. `Manager_DoesNotSeeAccountSupport` / `Admin_SeesOnlyAccountSupport` / `Manager_GetAccountSupportById_404`.
6. `InvalidTransition_409_WithAllowed` (Order New → Paid).
7. `Status_AutoAssigns_AndAudits`.
8. `Assign_ToOtherRole_400`.
9. `EmailBody_IsHtmlEncoded` — message `<script>alert(1)</script>` ⇒ nội dung mail giả không chứa `<script>`.

## 7. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd backend && dotnet build backend.slnx && dotnet test backend.slnx` | PASS / ≤ mốc |
| `migrate.ps1` + `\d customer_requests` | đủ cột |
| `curl -X POST localhost:5000/api/v1/requests -H "Content-Type: application/json" -d @order.json` (tạo file mẫu theo contract) | 201 + email thật tới hộp thư test (nếu SMTP dev cấu hình) |

## 8. Commit
`feat(requests): V13 phiếu yêu cầu theo loại với luồng trạng thái riêng, hàng đợi theo role, email xác nhận`
