# TASK-V4-20 — Thanh toán P7: trang Manager "Thanh toán" (đơn, giao dịch chưa khớp, kích hoạt tay, đánh dấu hoàn tiền)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-17 |
| Effort | M |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P7, quyết định D9, D11 |
| Skill | `backend-patterns`, `react-patterns`, `csharp-testing`, `react-testing` |

**Đặc tả gốc**: `10-THANH-TOAN-PREMIUM.md` mục 4.3, 9, 11.1, 13 (P7).

## 1. Mục tiêu (kiểm được)
1. `/admin/payments` chỉ vai trò **Manager** thấy và gọi được (Admin ⇒ 403, như các trang Manager khác).
2. Tab **Đơn**: lọc trạng thái, cổng, khoảng ngày; tìm theo mã `VTL…` hoặc email; phân trang như trang Phiếu yêu cầu. Mở `?code=VTL…` ⇒ lọc sẵn đơn đó.
3. Tab **Giao dịch chưa khớp**: `payment_events` có `outcome ∈ {unmatched, underpaid, duplicate_payment}` (chưa `resolved`), hiện số tiền, thời gian, nội dung CK (SePay `content`) / mã giao dịch.
4. Hành động (đều ghi nhật ký `StaffAuditActions` mới, có ghi chú):
   - **Kích hoạt tay** một đơn có sẵn (`pending`/`expired`/`underpaid`) ⇒ `MarkPaidAndGrantAsync` ⇒ thư biên nhận như đơn thường.
   - **Gán giao dịch chưa khớp**: nhập mã `VTL…` (đơn có sẵn) **hoặc** email tài khoản (khách chuyển tiền mà chưa từng tạo đơn / ghi sai mã) ⇒ kích hoạt + event `resolved`.
   - **Đánh dấu đã hoàn tiền** (đơn `paid`): ghi chú bắt buộc, ô chọn "Thu hồi Premium của đơn này" (mặc định **bật** khi đổi ý trong 14 ngày), hiện **số tiền hoàn đề xuất** theo 11.1 ⇒ đơn `refunded`, `refunded_at`.
   - **Đánh dấu đã xử lý** giao dịch chưa khớp (ghi chú bắt buộc) ⇒ `resolved`.
5. Dashboard Manager: ô "Doanh thu tháng này" — USD và VND **tách riêng**, chỉ đơn `paid` (không tính `refunded`/`reversed`), tháng theo giờ VN.

## 2. Hiện trạng (đã xác minh)
- Mẫu controller Manager: `backend/WebApi/Controllers/Admin/AdminRequestsController.cs` (`: StaffControllerBase`, `IStaffAudit _audit`, `_audit.LogAsync(action, "request", id, summary, ct: ct)`); policy `[Authorize(Policy = StaffPolicies.Manager)]` (vd `CatalogController.cs:18`); phân trang `Admin/Paging.cs`. CSRF: mọi POST `/api/v1/admin/*` cần header `X-ViTale-Staff: 1` (FE `adminFetch` đã gửi).
- `Domain/Constants/StaffAuditActions.cs`: hằng dạng `"request.assigned"`.
- Dashboard: `ReportsController` `GET overview` (dòng ~48) + `frontend/src/app/admin/dashboard/page.tsx`.
- Menu: `frontend/src/components/admin/adminNav.ts` (mảng `{ href, label, icon, roles }`, icon tên lucide).
- Trang mẫu FE: `frontend/src/app/admin/requests/page.tsx`.
- Test vai trò: `backend/WebApi.IntegrationTests/StaffRoleSeparationTests.cs`, `StaffTestAuth.cs`.

## 3. Phạm vi file
TẠO `backend/WebApi/Controllers/Admin/AdminPaymentsController.cs`; `StaffAuditActions.cs` (+3 hằng); `PaymentService.cs` (hàm hoàn tiền / xử lý event); `ReportsController.cs` (thêm 2 số vào `overview`); TẠO `frontend/src/app/admin/payments/page.tsx` (+ thành phần con nếu trang > 300 dòng); `adminNav.ts` (+ test); `frontend/src/lib/adminPayments.ts`; `admin/dashboard/page.tsx`; TẠO `backend/WebApi.IntegrationTests/AdminPaymentsTests.cs`; `docs/v4/PROGRESS.md`.

## 4. Các bước
1. **Hằng**: `PaymentManualGrant = "payment.manual_grant"`, `PaymentMarkRefunded = "payment.mark_refunded"`, `PaymentResolveEvent = "payment.resolve_event"`.
2. **API** `[Route("api/v1/admin/payments")]`, `Manager`:
   - `GET orders?status=&provider=&from=&to=&q=&page=&pageSize=` ⇒ `{ items: [{ code, provider, status, currency, amountMinor, paidAmountMinor, email, createdAt, paidAt, refundedAt, premiumUntil, managerNote }], total }` (`q` khớp `code` không phân biệt hoa thường hoặc email tài khoản chứa `q`).
   - `GET events?status=open|all&page=&pageSize=` ⇒ `{ items: [{ id, provider, providerEventId, eventType, outcome, amountMinor, currency, content (SePay `content` / PayPal `resource.id`), orderCode, receivedAt }], total }` — `content` đọc từ `payload` jsonb.
   - `POST orders/{code}/grant` `{ note }` ⇒ đơn phải ở `pending`/`expired`/`underpaid` ⇒ `MarkPaidAndGrantAsync(order.Id, order.PaidAmountMinor ?? order.AmountMinor, "manual-" + staffId, note)`.
   - `POST events/{id}/assign` `{ code?, email?, note }` (đúng 1 trong 2): có `code` ⇒ đơn theo `code`; có `email` ⇒ tìm tài khoản + traveler đã liên kết (không thấy ⇒ 404 `ACCOUNT_NOT_FOUND`) ⇒ tạo đơn mới bằng `CreateOrderAsync` với `provider` = provider của event, tiền tệ/giá chuẩn của cổng đó, `language = "vi"`, `consent_at = now`, `manager_note = "Tạo tay từ giao dịch {providerEventId}"`. Rồi `MarkPaidAndGrantAsync(order.Id, event.AmountMinor ?? order.AmountMinor, event.ProviderEventId, note)` ⇒ event `resolved`. Đơn đã `paid` ⇒ `409 PAYMENT_ALREADY_PAID`. (Không kiểm `PaymentEligibility` — Manager quyết.)
   - `POST orders/{code}/refunded` `{ note (bắt buộc, ≤ 500), revokePremium: bool }` ⇒ đơn phải `paid` ⇒ `UPDATE … SET status='refunded', refunded_at=now(), manager_note=… WHERE id=… AND status='paid'`; `revokePremium` ⇒ gói `subscription_id` `Cancel(now)` nếu đang Active.
   - `POST events/{id}/resolve` `{ note }` (bắt buộc) ⇒ `outcome = 'resolved'`; ghi chú lưu vào summary của audit (cắt 200 ký tự; bảng `payment_events` không có cột ghi chú).
   - `GET orders/{code}/refund-quote` ⇒ `{ daysUsed, amountMinor, currency, within14Days }`: `daysUsed = ceil((now − paid_at)/1 ngày)`, `amount = floor(amount_minor × max(0, 30 − daysUsed) / 30)` rồi làm tròn **xuống** tới cent (USD) / 1.000 đ (VND); `within14Days = now − paid_at ≤ 14 ngày`.
   - Mọi hành động ghi `_audit.LogAsync(hằng, "payment", code hoặc event id, tóm tắt ngắn không chứa email)`.
   - Lỗi: không thấy ⇒ 404 `PAYMENT_ORDER_NOT_FOUND` / `PAYMENT_EVENT_NOT_FOUND`; sai trạng thái ⇒ 409 `PAYMENT_INVALID_STATE`; thiếu ghi chú ⇒ 400 `VALIDATION_ERROR`.
3. Lưu ý: chức năng cấp Premium ở trang Người dùng (`UsersController.SetPremium`) là của vai trò **Admin** và không gắn tiền ⇒ không dùng cho thanh toán; Manager chỉ dùng trang này.
4. **Dashboard**: `overview` thêm `paymentsMonthUsdCents`, `paymentsMonthVnd` (tổng `paid_amount_minor` của đơn `status='paid'` có `paid_at` trong tháng hiện tại giờ VN). FE hiện ô "Doanh thu tháng này: 9.98 USD · 200.000 đ" (chỉ Manager thấy — kiểm cách dashboard tách vai trò).
5. **FE** `/admin/payments`: 2 tab, bảng, bộ lọc, nút hành động mở hộp thoại xác nhận (ghi chú bắt buộc, hiện số hoàn đề xuất), thông báo kết quả; chữ tiếng Việt (admin chỉ tiếng Việt như các trang admin khác). `adminNav.ts` thêm `{ href: '/admin/payments', label: 'Thanh toán', icon: 'Wallet', roles: ['Manager'] }` (kiểm icon `Wallet` có trong bộ icon đang map; không có ⇒ chọn icon có sẵn gần nghĩa).

## 5. Test (`AdminPaymentsTests.cs`, đăng nhập staff bằng `StaffTestAuth`)
1. Admin gọi `GET /admin/payments/orders` ⇒ 403; Manager ⇒ 200.
2. `grant` đơn `pending` ⇒ `paid` + gói + 1 audit `payment.manual_grant`; `grant` lại ⇒ 409.
3. `events/{id}/assign` từ event `unmatched`: theo `code` ⇒ đơn `paid`, event `resolved`; theo `email` (khách chưa có đơn) ⇒ tạo đơn mới đúng provider/tiền, `paid`, có gói; gửi cả `code` lẫn `email` ⇒ 400.
4. `refunded` với `revokePremium = true` ⇒ đơn `refunded`, gói `Cancelled`; `false` ⇒ gói vẫn Active; thiếu `note` ⇒ 400.
5. `refund-quote`: trả ngày 3, giá 499 ⇒ `floor(499 × 27/30)` = 449 cent; VND 100000 ngày 3 ⇒ 90000; ngày 15 ⇒ `within14Days = false`.
6. Tìm `q` theo email và theo mã.
7. `overview` Manager có 2 số doanh thu đúng (1 đơn USD paid + 1 VND paid + 1 refunded không tính).
8. Jest `adminNav`: Manager thấy "Thanh toán", Admin không.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~AdminPayments\|FullyQualifiedName~StaffRole"` | PASS |
| `npm test -- adminNav payments` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
Đăng nhập tài khoản Manager thử 3 hành động trên dữ liệu sandbox.

## 8. Commit
`feat(admin): V4-20 trang Thanh toán cho Manager (đơn, giao dịch chưa khớp, kích hoạt tay, hoàn tiền)`
