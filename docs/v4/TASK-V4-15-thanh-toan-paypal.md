# TASK-V4-15 — Thanh toán P2: PayPal (Orders v2 chuyển trang + webhook)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-14; P0 xong phần PayPal **sandbox** (để kiểm tay) |
| Effort | H |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P2 |
| Skill | `backend-patterns`, `security-review`, `csharp-testing` |

**Đặc tả gốc**: `10-THANH-TOAN-PREMIUM.md` mục 6 (bảng API, rate limit), 7.1–7.4, 7.6. JSON tạo đơn, tên header, tên sự kiện, cách kiểm số tiền **phải đúng như ở đó**. Chỗ đánh dấu **[SANDBOX]** ⇒ code theo đặc tả + dự phòng đã ghi, rồi kiểm thật trên sandbox và ghi kết quả vào `docs/v4/FINDINGS.md`.

## 1. Mục tiêu (kiểm được)
1. `GET /api/v1/payments/offer` trả đúng mục 6 (kể cả khi `PAYMENTS_ENABLED=false`: `{ enabled: false, … }`).
2. `POST /api/v1/payments/paypal/orders` (đủ điều kiện, `consent: true`) ⇒ `{ code, approveUrl }`; PayPal nhận JSON đúng 7.2 (return URL dạng `https://vitale.com.vn/{lang}/premium?return=CODE`, cancel `…/premium?cancelled=CODE`).
3. `POST …/paypal/orders/{code}/capture` gọi lặp an toàn; chỉ `paid` khi đủ 4 điều kiện 7.3 bước 4.
4. Webhook `POST /api/v1/payments/paypal/webhook`: chữ ký sai ⇒ 400, không ghi gì; đúng ⇒ xử lý 7 sự kiện đúng 7.4; trùng ⇒ xử lý 1 lần.
5. `GET /payments/orders/{code}`, `GET /payments/orders/unseen`, `POST /payments/orders/{code}/seen` chạy cho chủ đơn; người khác ⇒ 404.
6. Khách đóng tab sau khi duyệt ở PayPal vẫn được `paid` nhờ webhook `CHECKOUT.ORDER.APPROVED`.

## 2. Hiện trạng (đã xác minh)
- Chưa có gì về thanh toán ngoài V4-14 (`PaymentService`, `PaymentOptions`, bảng).
- Lỗi chuẩn: `throw new AppException(code, status, message, details?)` ⇒ `ExceptionHandlingMiddleware` trả `{ errorCode, message, traceId, timestamp, details }`.
- Bảng rate limit `Program.cs` ~dòng 322–351: bộ `(Prefix, ByIp, Limit, Window)`, khớp theo `StartsWith` theo thứ tự; `ByIp=false` ⇒ theo traveler đã đăng ký.
- Mẫu controller đọc traveler: `BaseController.CurrentTraveler` / `GetCurrentTravelerAsync()`.
- `IHttpClientFactory` đã dùng (client `"Health"`).
- Endpoint không cần đăng nhập (webhook) vẫn đi qua `AnonymousIdentityMiddleware` — sau V4-06 middleware chỉ đọc cookie, không tạo traveler ⇒ ổn.

## 3. Phạm vi file
TẠO `backend/Infrastructure/Services/Payments/IPayPalClient.cs`, `PayPalClient.cs`, `PayPalModels.cs` (record tối thiểu cho các trường dùng tới); `PaymentService.cs` (thêm `PayPalCaptureAsync`, xử lý sự kiện); TẠO `backend/WebApi/Controllers/PaymentsController.cs`, `PaymentWebhooksController.cs`; `Program.cs` (HttpClient `"PayPal"` timeout 20 giây, DI, 3 luật rate limit); TẠO `backend/WebApi.IntegrationTests/PayPalPaymentTests.cs` (+ `FakePayPalClient`); `docs/v4/PROGRESS.md`, `docs/v4/FINDINGS.md`.

## 4. Các bước
1. **`IPayPalClient`**: `CreateOrderAsync(PaymentOrder, string lang)` ⇒ `(string Id, string? ApproveUrl)`; `CaptureAsync(string providerOrderId, Guid orderId)` ⇒ `PayPalOrderView`; `GetOrderAsync(string providerOrderId)` ⇒ `PayPalOrderView`; `VerifyWebhookAsync(IHeaderDictionary headers, JsonElement evt)` ⇒ `bool`. `PayPalOrderView` = `{ Status, CaptureId?, CaptureStatus?, Currency?, Value?, CustomId? }` lấy từ `purchase_units[0]` và `purchase_units[0].payments.captures[0]` (`custom_id`: lấy ở capture, thiếu thì ở purchase unit — [SANDBOX]).
2. **`PayPalClient`** (không thêm SDK): token theo 7.1 (cache trong biến + `SemaphoreSlim`, hết hạn `expires_in − 60` giây); create theo 7.2 (header `PayPal-Request-Id: {order.Id}`, `value` = `(PriceUsdCents/100m).ToString("0.00", CultureInfo.InvariantCulture)`, link `payer-action` rồi `approve`); capture theo 7.3 bước 2 (`PayPal-Request-Id: cap-{orderId}`, body `{}`), HTTP không 2xx ⇒ gọi `GetOrderAsync`; verify theo 7.4 bước 2. Không log body/secret; log `debug_id` header nếu lỗi.
3. **`PaymentService.PayPalCaptureAsync(PaymentOrder)`** đúng 7.3 bước 1–6; điều kiện hợp lệ so **chuỗi** `Value == "4.99"` (lấy từ cấu hình, cùng cách định dạng) và `Currency == "USD"` và `CustomId == order.Id.ToString()`.
4. **`PaymentsController`** (`[Route("api/v1/payments")]`):
   - `GET offer` (không bắt đăng nhập; dùng `TryGetTraveler()`): `{ enabled, priceUsd, priceVnd, days, eligible, reason, premiumUntil, premiumDailyLimit }`; `premiumDailyLimit` = giá trị đang dùng cho nhóm Premium trong `ChatQuotaService` (đọc cùng nguồn cấu hình `CHAT_PREMIUM_DAILY_LIMIT` và cùng mặc định — không tạo mặc định thứ hai); `premiumUntil` = `ExpiresAt` lớn nhất của gói `CreatedByAdmin == false && PaymentProviderTxnId != null && Status == Active && ExpiresAt > now`, không có ⇒ null. `enabled = Enabled && reason != "DISABLED"`.
   - `POST paypal/orders` body `{ consent: bool, language: "en"|"vi" }`: `!Enabled` ⇒ 404; không đủ điều kiện ⇒ `403 PAYMENT_NOT_ELIGIBLE` `details: { reason }`; `consent != true` ⇒ `400 PAYMENT_CONSENT_REQUIRED`; `language` khác `en`/`vi` ⇒ `en`. Tạo đơn ⇒ `CreateOrderAsync` PayPal ⇒ lỗi/không link ⇒ đơn `failed` + `502 PAYMENT_PROVIDER_ERROR`.
   - `POST paypal/orders/{code}/capture`, `POST paypal/orders/{code}/cancel` (`pending` ⇒ `cancelled` bằng `UPDATE … WHERE status='pending'`), `GET orders/{code}` ⇒ `{ code, provider, status, premiumUntil }` (trước khi trả: đơn `pending` quá `expires_at` ⇒ đổi `expired` bằng `UPDATE` có điều kiện), `GET orders/unseen` ⇒ đơn `paid` có `seen_at` null mới nhất của traveler hoặc `204`, `POST orders/{code}/seen`.
   - Mọi endpoint đơn: tìm theo `code` **và** `traveler_id` hiện tại; không thấy ⇒ `404 PAYMENT_ORDER_NOT_FOUND`. Tất cả trừ `offer` cần traveler đã đăng ký (`[Authorize]` như các controller khác).
5. **`PaymentWebhooksController`** `POST api/v1/payments/paypal/webhook` (`[AllowAnonymous]`): `Request.EnableBuffering()`, đọc thân gốc, parse `JsonDocument`; `VerifyWebhookAsync` false ⇒ log Warning (không log thân) + `400`; ghi `payment_events` (`provider="paypal"`, `provider_event_id = evt.id`, `event_type`, `payload` = thân gốc) — trùng unique ⇒ `200`; xử lý theo 7.4 bước 4 (gọi `PaymentService`); thư Manager ở các ca 7.4 ⇒ để `// P4: thư Manager` (P4 làm); trả `200`. `REVERSED` ⇒ gói của đơn `Cancel(now)`. Lỗi bất ngờ khi xử lý (sau khi đã ghi event) ⇒ log Error, trả `500` (PayPal gửi lại; lần sau trùng event ⇒ cần xử lý lại: **chỉ** coi là trùng nếu event đã có `outcome` khác `null` — ghi event với `outcome = null` trước, cập nhật `outcome` sau khi xử lý xong).
6. **Rate limit** thêm 3 dòng: `("/api/v1/payments/paypal/orders", false, 10, 60)`, `("/api/v1/payments/vietqr/orders", false, 10, 60)`, `("/api/v1/payments/orders", false, 60, 60)`.
7. `FrontendUrl` cho return/cancel URL lấy từ `PaymentOptions.FrontendUrl` (không từ request).

## 5. Test (`PayPalPaymentTests.cs` — thay `IPayPalClient` bằng `FakePayPalClient` ghi lại lời gọi; **riêng** 1 test cho `PayPalClient` thật dùng `HttpMessageHandler` giả để so JSON tạo đơn)
1. JSON tạo đơn (handler giả bắt request): đúng các khoá/giá trị mục 7.2, `value = "4.99"`, header `PayPal-Request-Id` = id đơn, `return_url` = `{FrontendUrl}/vi/premium?return={code}`.
2. Chưa `consent` ⇒ 400 `PAYMENT_CONSENT_REQUIRED`; chưa xác minh ⇒ 403 `reason = EMAIL_UNVERIFIED`; `PAYMENTS_ENABLED=false` ⇒ `POST` 404, `offer.enabled = false`.
3. Capture `COMPLETED`, `USD`, `4.99`, `custom_id` đúng ⇒ `paid`, có gói; `4.98` ⇒ không `paid`; `custom_id` khác ⇒ không `paid`.
4. Capture trả 422 ⇒ client gọi `GetOrder` ⇒ order đã `COMPLETED` ⇒ `paid`.
5. Capture 2 lần ⇒ 1 gói.
6. Webhook: verify false ⇒ 400, `payment_events` rỗng; `CHECKOUT.ORDER.APPROVED` ⇒ gọi capture ⇒ `paid`; gửi lại cùng `id` ⇒ không gọi capture lần 2; `PAYMENT.CAPTURE.DENIED` ⇒ `failed`; `PAYMENT.CAPTURE.REVERSED` ⇒ `reversed` + gói `Cancelled`; `PAYMENT.CAPTURE.REFUNDED` ⇒ `refunded`, gói **vẫn** Active; event không tìm được đơn ⇒ outcome `unmatched`, 200.
7. `GET orders/{code}` của người khác ⇒ 404; đơn `pending` quá hạn ⇒ `expired`.
8. Rate limit: 11 lần `POST paypal/orders` trong 1 phút ⇒ lần 11 `429`.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~PayPal\|FullyQualifiedName~PaymentCore"` | PASS |
| `scripts/verify.ps1` | PASS |
| Kiểm tay sandbox (mục 7) | Ghi kết quả từng chỗ [SANDBOX] vào FINDINGS |

## 7. Việc chủ dự án làm tay (sau khi FE V4-18 xong cũng được — ghi trong PROGRESS là "chờ sandbox")
Cần đã duyệt G1 (`PAYMENTS_TEST_EMAILS`) **hoặc** chọn cách kiểm khác. Đặt trên Cloud Run: `PAYPAL_ENV=sandbox`, Client ID/Secret sandbox, Webhook ID sandbox (webhook sandbox trỏ `https://vitale.com.vn/api/v1/payments/paypal/webhook`), `PAYMENTS_TEST_EMAILS=<email của bạn>`, `PAYMENTS_ENABLED=true`. Dùng tài khoản người mua sandbox: (1) mua thành công; (2) huỷ ở PayPal; (3) duyệt xong đóng tab ngay ⇒ sau ≤ 1 phút đơn vẫn `paid`; (4) hoàn tiền từ sandbox dashboard ⇒ đơn `refunded`. Gửi agent: mã đơn + giờ, để agent đọc `payment_events.payload` (qua bạn chạy SQL `select event_type, payload from payment_events where …` và dán kết quả **đã che email**) và chốt các chỗ [SANDBOX].

## 8. Commit
`feat(payments): V4-15 thanh toán PayPal (tạo đơn, capture, webhook có xác minh chữ ký)`
