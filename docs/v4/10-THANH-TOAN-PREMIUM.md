# V4 — Thanh toán Premium (PayPal + chuyển khoản QR qua SePay) & 2 lỗi chat

- **Bản 3: 15/10/2026** — trang mua là màn `premium` của site khách (thêm vào `ActiveScreen`), trạng thái phụ bằng query `?return=` / `?cancelled=` / `?qr=` (mục 3, 7.2, 7.5). Task chi tiết: `TASK-V4-14` … `TASK-V4-22`; C1 = `TASK-V4-04`, C2 = `TASK-V4-05`.
- Bản 2: 14/10/2026 23:50 — chốt C1, C2 (mục 14). Bản 1: 14/10/2026 23:30. Dựa trên: code `main` @ `34e50b3`, quyết định của chủ dự án (mục 1), tài liệu chính thức đã tra (mục 12).
- Đọc trước: `AGENTS.md`, `docs/QUY-TRINH.md`, `docs/LESSONS.md` (toàn bộ), `docs/v4/00-KIEM-KE-VA-KE-HOACH.md`.
- **Thời điểm làm**: sau Đợt 1–2 của `00-KIEM-KE-VA-KE-HOACH.md` (đặc biệt T2 OAuth, T5 thông báo lỗi, T6 cookie, T7 proxy). Việc **P0** (tạo tài khoản PayPal/SePay) làm được ngay vì mất vài ngày duyệt.
- Hướng dẫn cho người đứng tên tài khoản: `docs/v4/11-HUONG-DAN-NGUOI-DUNG-TEN.md`.

> Quy ước cho AI thực hiện: làm đúng thứ tự task; mỗi task 1 commit; **không tự đổi** giá, thời hạn, tên trạng thái, tên endpoint, tên biến môi trường trong tài liệu này. Gặp chỗ tài liệu khác code thật ⇒ DỪNG, ghi `docs/v4/FINDINGS.md`, hỏi chủ dự án. Mục đánh dấu **[SANDBOX]** là chi tiết chưa xác minh 100% từ tài liệu — phải kiểm trên môi trường thử trước khi dựa vào.

---

## 1. Quyết định đã chốt (14/10/2026)

| # | Nội dung |
|---|---|
| D1 | Sản phẩm duy nhất: **Premium 30 ngày**. Quyền lợi = đúng như người đã quét QR búp bê: giới hạn chat của nhóm Premium (`CHAT_PREMIUM_DAILY_LIMIT`, không đặt số mới). Model 3D Nàng Tấm vốn dùng được cho mọi người — không đổi. |
| D2 | Giá: **4,99 USD** (PayPal) · **100.000 đ** (chuyển khoản QR). Giá chỉ nằm ở server (biến môi trường), không bao giờ lấy từ trình duyệt. |
| D3 | **Không tự gia hạn.** Mỗi lần mua cộng thêm 30 ngày, tính từ lúc hết hạn hiện tại nếu còn hạn (cộng dồn), hoặc từ lúc thanh toán nếu đã hết. |
| D4 | Bắt **đăng nhập + email đã xác minh** mới mua được. |
| D5 | Người đã có búp bê (quét QR) ⇒ **ẩn** nút mua (đã có Premium vĩnh viễn). Hiện chỉ có 1 loại búp bê. |
| D6 | "Búp bê của tôi": người mua online thấy thẻ Nàng Tấm **"Bản online · còn N ngày"**; hết hạn ⇒ thẻ mờ **"Hết hạn — Gia hạn"**, chat về giới hạn thường. |
| D7 | Hiệu ứng **mở khoá + chúc mừng mới**, dùng chung cho mua online và quét QR. Làm **bản xem thử để chủ dự án duyệt trước** khi code. |
| D8 | Cổng: **PayPal** cho khách nước ngoài (làm trước, nộp Polar để sau); **chuyển khoản QR qua SePay** vào tài khoản **MB Bank cá nhân của người khác** (người đó tự làm bước liên kết theo file 11). |
| D9 | Hoàn tiền (phương án a): không hoàn khi đổi ý **sau 14 ngày**; **trong 14 ngày** kể từ lúc mua, khách yêu cầu ⇒ hoàn phần ngày chưa dùng. Luôn hoàn / mở bù khi lỗi hệ thống, trả trùng, trả sai. **Manager xử lý tay** toàn bộ việc hoàn tiền. |
| D10 | Thông báo: hiện trên web **và** email biên nhận cho khách **và** email báo Manager. |
| D11 | Mọi xử lý ngoại lệ (chuyển sai nội dung, thiếu tiền, trả trùng, khiếu nại) giai đoạn này **làm tay** trong trang admin Manager. |
| D12 | Chưa đăng ký kinh doanh; chạy thử. (Thuế: xem 11.3 — chủ dự án tự hỏi chi cục thuế.) |

---

## 2. Bức tranh tổng

```
Khách (đã đăng nhập, email đã xác minh, chưa có búp bê)
  └─ /en/premium  (hoặc /vi/premium)
       ├─ [Pay with PayPal 4.99 USD] ─► BE tạo payment_order + PayPal order ─► chuyển sang trang PayPal
       │        ◄─ PayPal trả về /{lang}/premium?return=VTL… ─► BE capture ─► paid ─► Premium +30 ngày ─► hiệu ứng
       │        (khách đóng tab sau khi duyệt) ◄─ webhook CHECKOUT.ORDER.APPROVED ─► BE capture
       │        ◄─ webhook PAYMENT.CAPTURE.COMPLETED / REFUNDED / REVERSED / DENIED, CUSTOMER.DISPUTE.CREATED
       └─ [Chuyển khoản QR 100.000 đ] ─► BE tạo payment_order (mã VTLxxxxxxxx) ─► hiện ảnh VietQR + nội dung CK
                ◄─ ngân hàng MB ─► SePay ─► webhook (HMAC) ─► khớp mã + số tiền ─► paid ─► Premium +30 ngày
                FE hỏi trạng thái 3 giây/lần ─► thấy paid ─► hiệu ứng
Manager: /admin/payments — đơn, giao dịch không khớp, kích hoạt tay, đánh dấu đã hoàn tiền.
Email: biên nhận cho khách (EN/VI theo ngôn ngữ lúc mua) + báo Manager.
```

Một nguyên tắc duy nhất cho mọi đường: **chỉ server mới đánh dấu "đã trả"**, sau khi (a) PayPal trả capture `COMPLETED` từ chính API của PayPal hoặc webhook đã xác minh chữ ký, hoặc (b) SePay gửi webhook đã xác minh HMAC. Trang "thành công" ở trình duyệt chỉ để hiển thị.

---

## 3. Hiện trạng code liên quan (đã đọc)

| Thành phần | Hiện trạng | Dùng lại thế nào |
|---|---|---|
| `Domain/Entities/PremiumSubscription.cs` | Gói `Monthly` (30 ngày) / `Yearly`, trạng thái Pending → Active → Expired/Cancelled, cột `PaymentProviderTxnId`, `CreatedByAdmin`. | Mỗi lần mua = 1 dòng `Monthly`. Thêm hàm tạo **cộng dồn** (P1). |
| `Application/Services/SubscriptionService.cs` | `CreateAsync`, `GrantAdminAsync`, `CancelAsync`, `ExpireOverdueAsync`. | Thêm `GrantPaidAsync(travelerId, orderId, ct)` (P1). |
| `Infrastructure/Services/ChatQuotaService.cs` | Premium = gói đang hiệu lực **hoặc** có búp bê (`IsPremiumAsync`). | Không đổi. |
| `Infrastructure/Repositories/PremiumSubscriptionRepository.GetActiveByTravelerAsync` | Lọc `Status == Active && ExpiresAt > now`. | Gói cộng dồn có `StartedAt` ở tương lai vẫn "active" — chấp nhận được vì gói trước đang phủ thời gian. |
| `Infrastructure/Services/DollOwnershipService.GetMineAsync` | Búp bê từ `DollToken` (QR), vĩnh viễn. | **Không** tạo `DollToken` cho người mua online. Thêm trường `onlinePass` vào `MyDollsResponse` (P4). |
| `frontend/src/components/dolls/UnlockCelebration.tsx` | Hiệu ứng con dấu 160 px, chỉ dùng ở `app/scan/ScanClient.tsx`. | Thay bằng hiệu ứng mới (P6), dùng ở cả 2 nơi. |
| `frontend/src/components/Chat/QuotaExhaustedModal.tsx` | Nút "Upgrade to Premium" → `GuestLockOverlay` chuyển tới trang Liên hệ. | Đổi sang `/{lang}/premium` (P5). |
| `Application/Interfaces/Services/IEmailService.cs`, `SmtpEmailService.cs` | Có mẫu thư phiếu yêu cầu, gửi Manager qua `REQUESTS_NOTIFY_EMAIL`. | Thêm 2 thư (P4). |
| `frontend/src/components/admin/adminNav.ts` | Menu theo vai trò. | Thêm "Thanh toán" cho `Manager` (P7). |
| `Domain/Constants/StaffAuditActions.cs` | Hằng nhật ký thao tác. | Thêm hằng `payment.*` (P7). |
| `frontend/src/lib/routes.ts` (`SCREEN_PATH`) | Đường dẫn màn hình. | (Bản 3) Thêm màn `premium` vào `ActiveScreen` (`types.ts`) và `SCREEN_PATH` (`premium: 'premium'`); tạo `app/[lang]/premium/page.tsx` đúng mẫu `app/[lang]/contact/page.tsx` (trả `null`, `screenMetadata(params, 'premium')`); `Canvas` render màn này. Mọi trang `/{lang}/*` đều là màn của `Canvas` và `screenFromPath` không nhận route con ⇒ **không** tạo `/premium/return`; trạng thái phụ dùng query: `?return=CODE` (PayPal quay về), `?cancelled=CODE` (khách huỷ ở PayPal), `?qr=CODE` (đang chờ chuyển khoản). |

---

## 4. Dữ liệu (migration duy nhất, trong P1)

Tên cột đặt tường minh bằng `HasColumnName("snake_case")` trong `ApplicationDbContext.OnModelCreating` (quy ước `AGENTS.md`). Id dùng `Guid.CreateVersion7()`.

### 4.1 `payment_orders`

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | uuid PK | |
| `code` | varchar(16) **unique** | `VTL` + 8 ký tự từ bảng `23456789ABCDEFGHJKMNPQRSTUVWXYZ` (bỏ 0/O/1/I/L dễ nhầm). Dùng làm nội dung chuyển khoản, `invoice_id` PayPal, mã hiển thị cho khách. |
| `traveler_id` | uuid FK → travelers (Restrict) | |
| `account_id` | uuid FK → passport_accounts (Restrict) | để Manager tra cứu email |
| `provider` | varchar(16) | `paypal` \| `sepay` |
| `product` | varchar(32) | `premium_30d` |
| `currency` | char(3) | `USD` \| `VND` |
| `amount_minor` | int | USD tính **cent** (499); VND tính **đồng** (100000) |
| `status` | varchar(20) | xem 4.3 |
| `provider_order_id` | varchar(64) null, **unique** | id order PayPal |
| `provider_payment_id` | varchar(64) null, **unique** | id capture PayPal / `id` giao dịch SePay |
| `paid_amount_minor` | int null | số tiền thực nhận |
| `language` | char(2) | `en`/`vi` — ngôn ngữ email |
| `consent_at` | timestamptz | lúc khách tick ô đồng ý (bắt buộc) |
| `created_at`, `expires_at`, `paid_at`, `seen_at`, `refunded_at` | timestamptz (null trừ `created_at`, `expires_at`) | `expires_at`: PayPal = +3 giờ (order PayPal hết hạn sau 3 giờ); SePay = +30 phút (chỉ để ẩn QR, **tiền về muộn vẫn nhận**). `seen_at`: FE đã chiếu hiệu ứng. |
| `subscription_id` | uuid null FK → premium_subscriptions | gói đã cấp |
| `manager_note` | varchar(500) null | |

Chỉ mục: `(traveler_id, created_at desc)`, `(status, created_at desc)`.

### 4.2 `payment_events` (chống xử lý trùng + nhật ký + giao dịch không khớp)

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `id` | uuid PK | |
| `provider` | varchar(16) | |
| `provider_event_id` | varchar(80) | PayPal: `id` của webhook event; SePay: `id` giao dịch (số) dạng chuỗi |
| `event_type` | varchar(60) | PayPal: `event_type`; SePay: `transfer_in` |
| `order_id` | uuid null FK → payment_orders | |
| `outcome` | varchar(24) | `processed` \| `ignored` \| `unmatched` \| `underpaid` \| `duplicate_payment` \| `resolved` |
| `amount_minor`, `currency` | null | |
| `payload` | jsonb | thân webhook gốc (đã parse), giữ để đối chiếu |
| `received_at` | timestamptz | |

**Unique `(provider, provider_event_id)`** ⇒ webhook gửi lặp chỉ ghi 1 lần (đúng khuyến nghị của SePay: unique theo `id`).

### 4.3 Trạng thái `payment_orders.status`

| Trạng thái | Ý nghĩa | Chuyển sang |
|---|---|---|
| `pending` | Đã tạo, chờ trả | `paid`, `expired`, `cancelled`, `failed`, `underpaid` |
| `expired` | Quá `expires_at` chưa trả (đánh dấu lười khi đọc) | `paid` (SePay tiền về muộn; PayPal không) |
| `cancelled` | Khách bấm huỷ ở PayPal | — |
| `failed` | PayPal từ chối (`PAYMENT.CAPTURE.DENIED` / capture lỗi thẻ) | — |
| `underpaid` | SePay nhận **ít hơn** giá | `paid` (Manager kích hoạt tay) |
| `paid` | Đã trả đủ, đã cấp Premium | `refunded`, `reversed` |
| `refunded` | Manager đã hoàn tiền (đánh dấu tay, hoặc webhook `PAYMENT.CAPTURE.REFUNDED`) | — |
| `reversed` | PayPal rút tiền lại (khiếu nại thẻ) | — |

Chuyển trạng thái chỉ bằng câu SQL có điều kiện (ví dụ `UPDATE … SET status='paid' … WHERE id=@id AND status IN ('pending','expired','underpaid')`) và kiểm số dòng bị ảnh hưởng ⇒ an toàn khi webhook và trang return chạy cùng lúc.

---

## 5. Cấu hình (biến môi trường)

Đặt trên Cloud Run (secret qua Secret Manager như các secret khác), mẫu trong `.env.example`. **Không** đưa vào `appsettings.json`.

| Biến | Ví dụ | Bí mật |
|---|---|---|
| `PAYMENTS_ENABLED` | `false` | — (công tắc: `false` ⇒ ẩn nút mua, API trả 404) |
| `PREMIUM_DAYS` | `30` | — |
| `PREMIUM_PRICE_USD_CENTS` | `499` | — |
| `PREMIUM_PRICE_VND` | `100000` | — |
| `PAYPAL_ENV` | `sandbox` \| `live` | — |
| `PAYPAL_CLIENT_ID` | | có |
| `PAYPAL_CLIENT_SECRET` | | có |
| `PAYPAL_WEBHOOK_ID` | | có |
| `SEPAY_WEBHOOK_SECRET` | khoá HMAC lấy ở SePay | có |
| `VIETQR_BANK` | `MBBank` | — (đã kiểm: `vietqr.app/banks.json` ⇒ MB: `short_name` `MBBank`, `bin` `970422`) |
| `VIETQR_ACCOUNT_NO` | số tài khoản MB | — |
| `VIETQR_ACCOUNT_NAME` | TÊN CHỦ TK (in hoa, không dấu) | — |
| `PAYMENT_NOTIFY_EMAIL` | mặc định = `REQUESTS_NOTIFY_EMAIL` | — |

PayPal base URL: `sandbox` ⇒ `https://api-m.sandbox.paypal.com`, `live` ⇒ `https://api-m.paypal.com`.

---

## 6. API mới

Tất cả dưới `/api/v1/payments`. Trả lỗi theo đúng khung `{ errorCode, message, traceId }` của `ExceptionHandlingMiddleware`.

| Method + path | Ai gọi | Mô tả |
|---|---|---|
| `GET /payments/offer` | FE (ẩn danh hoặc đăng nhập) | `{ enabled, priceUsd: "4.99", priceVnd: 100000, days: 30, eligible, reason }`. `reason`: `LOGIN_REQUIRED` \| `EMAIL_UNVERIFIED` \| `OWNS_DOLL` \| null. Kèm `premiumUntil` nếu đang có Premium mua online. |
| `POST /payments/paypal/orders` | khách đủ điều kiện | Body `{ consent: true, language: "en" \| "vi" }` ⇒ `{ code, approveUrl }`. |
| `POST /payments/paypal/orders/{code}/capture` | trang return | Capture nếu chưa; trả trạng thái đơn. Gọi lặp an toàn. |
| `POST /payments/paypal/orders/{code}/cancel` | trang cancel | `pending` ⇒ `cancelled`. |
| `POST /payments/vietqr/orders` | khách đủ điều kiện | Body như PayPal ⇒ `{ code, amount: 100000, bankName: "MB Bank", accountNo, accountName, content: code, qrImageUrl, expiresAt }`. Nếu khách đã có đơn SePay `pending` chưa hết hạn ⇒ **trả lại đơn đó** (không tạo mã mới — tránh khách chuyển 2 mã). |
| `GET /payments/orders/{code}` | chủ đơn | `{ code, provider, status, premiumUntil }` — FE hỏi 3 giây/lần ở trang QR. Đơn của người khác ⇒ 404. |
| `GET /payments/orders/unseen` | FE sau đăng nhập | Đơn `paid` có `seen_at` null mới nhất (để chiếu hiệu ứng khi khách trả xong rồi đóng tab). |
| `POST /payments/orders/{code}/seen` | FE | Ghi `seen_at`. |
| `POST /payments/paypal/webhook` | PayPal | Xem 7.4. **Không** cookie/JWT. |
| `POST /payments/sepay/webhook` | SePay | Xem 8.3. **Không** cookie/JWT. |
| `GET/POST /admin/payments/...` | Manager | Xem P7. |

Điều kiện "đủ điều kiện mua" (dùng chung 1 hàm `PaymentEligibility`): `PAYMENTS_ENABLED=true` · traveler đã đăng ký · tài khoản `IsEmailVerified` và chưa xoá/khoá · **không** sở hữu búp bê QR (`DollTokens` có `UserId == traveler && RevokedAt == null && ClaimedAt != null`). Không đủ ⇒ `403 PAYMENT_NOT_ELIGIBLE` với `details.reason`.

Rate limit (thêm vào bảng luật trong `Program.cs`): `/api/v1/payments/paypal/orders` và `/api/v1/payments/vietqr/orders` 10/phút/traveler; `/api/v1/payments/orders` 60/phút/traveler (polling); 2 webhook không giới hạn riêng (dùng mức mặc định).

---

## 7. Luồng PayPal (Orders v2, chuyển trang)

### 7.1 Lấy token
`POST {base}/v1/oauth2/token`, Basic `base64(CLIENT_ID:CLIENT_SECRET)`, body `grant_type=client_credentials`. Giữ token trong bộ nhớ tới `expires_in − 60 giây`. Dùng `IHttpClientFactory` client tên `PayPal`, timeout 20 giây.

### 7.2 Tạo đơn
1. Kiểm đủ điều kiện, `consent == true` (không ⇒ 400 `PAYMENT_CONSENT_REQUIRED`).
2. Tạo `payment_orders` (`pending`, `USD`, 499, `expires_at = now + 3h`).
3. `POST {base}/v2/checkout/orders`, header `PayPal-Request-Id: {order.id}`:
```json
{
  "intent": "CAPTURE",
  "purchase_units": [{
    "reference_id": "VTLXXXXXXXX",
    "custom_id": "<order.id>",
    "invoice_id": "VTLXXXXXXXX",
    "description": "ViTale Premium - 30 days",
    "amount": { "currency_code": "USD", "value": "4.99" }
  }],
  "payment_source": { "paypal": { "experience_context": {
    "brand_name": "ViTale",
    "payment_method_preference": "IMMEDIATE_PAYMENT_REQUIRED",
    "shipping_preference": "NO_SHIPPING",
    "user_action": "PAY_NOW",
    "return_url": "https://vitale.com.vn/{lang}/premium?return=VTLXXXXXXXX",
    "cancel_url": "https://vitale.com.vn/{lang}/premium?cancelled=VTLXXXXXXXX"
  } } }
}
```
   `value` luôn định dạng `"4.99"` (chuỗi, 2 chữ số thập phân, văn hoá Invariant). Host trong URL lấy từ cấu hình `FrontendUrl`, không lấy từ request.
4. Lưu `provider_order_id = response.id`. Lấy link `rel == "payer-action"` (nếu không có, lấy `rel == "approve"`) ⇒ trả `approveUrl`. Không có link nào ⇒ đơn `failed`, 502 `PAYMENT_PROVIDER_ERROR`.

### 7.3 Capture (trang return gọi, hoặc webhook `CHECKOUT.ORDER.APPROVED`)
Một hàm duy nhất `PayPalCaptureAsync(order)`:
1. Đơn đã `paid` ⇒ trả luôn.
2. `POST {base}/v2/checkout/orders/{provider_order_id}/capture`, body `{}`, header `PayPal-Request-Id: cap-{order.id}`.
3. Nếu HTTP 2xx: đọc `purchase_units[0].payments.captures[0]`. Nếu HTTP 409/422 hoặc lỗi khác: **`GET {base}/v2/checkout/orders/{id}`** và đọc cùng chỗ (không dựa vào tên mã lỗi — chưa xác minh đủ).
4. Hợp lệ khi: capture `status == "COMPLETED"` **và** `amount.currency_code == "USD"` **và** `amount.value == "4.99"` **và** `custom_id` (ở capture **hoặc** purchase unit — [SANDBOX] vị trí có thể khác) `== order.id`. ⇒ `MarkPaidAndGrant` (mục 9).
5. Capture `PENDING` ⇒ giữ đơn `pending`, chờ webhook `PAYMENT.CAPTURE.COMPLETED`. Capture `DECLINED`/`FAILED` ⇒ `failed`.
6. Order PayPal còn `PAYER_ACTION_REQUIRED`/`CREATED` (khách chưa duyệt) ⇒ trả `pending`, không làm gì.

### 7.4 Webhook PayPal
Đăng ký (P0) đúng 7 sự kiện: `CHECKOUT.ORDER.APPROVED`, `PAYMENT.CAPTURE.COMPLETED`, `PAYMENT.CAPTURE.PENDING`, `PAYMENT.CAPTURE.DENIED`, `PAYMENT.CAPTURE.REFUNDED`, `PAYMENT.CAPTURE.REVERSED`, `CUSTOMER.DISPUTE.CREATED`.

Xử lý:
1. Đọc **thân gốc** (bật `Request.EnableBuffering()`), parse JSON.
2. Xác minh: `POST {base}/v1/notifications/verify-webhook-signature` với `auth_algo`, `cert_url`, `transmission_id`, `transmission_sig`, `transmission_time` lấy từ các header `PAYPAL-AUTH-ALGO`, `PAYPAL-CERT-URL`, `PAYPAL-TRANSMISSION-ID`, `PAYPAL-TRANSMISSION-SIG`, `PAYPAL-TRANSMISSION-TIME`; `webhook_id = PAYPAL_WEBHOOK_ID`; `webhook_event` = JSON đã parse. Chỉ chấp nhận `verification_status == "SUCCESS"`; ngược lại ghi log Warning + trả **400** (không ghi `payment_events`).
3. Ghi `payment_events` (unique `(paypal, event.id)`); trùng ⇒ trả 200 ngay.
4. Theo `event_type`:
   - `CHECKOUT.ORDER.APPROVED`: tìm đơn theo `resource.id` = `provider_order_id` ⇒ `PayPalCaptureAsync`.
   - `PAYMENT.CAPTURE.COMPLETED`: tìm đơn theo `resource.custom_id` (== order.id), dự phòng `resource.supplementary_data.related_ids.order_id` [SANDBOX] ⇒ kiểm số tiền như 7.3 ⇒ `MarkPaidAndGrant`.
   - `PAYMENT.CAPTURE.PENDING`: chỉ ghi nhận.
   - `PAYMENT.CAPTURE.DENIED`: đơn `pending` ⇒ `failed`.
   - `PAYMENT.CAPTURE.REFUNDED`: đơn `paid` ⇒ `refunded`, gửi mail Manager; **không** tự thu hồi Premium (Manager quyết ở P7). Cách tìm đơn: link `rel == "up"` trỏ tới capture ⇒ so `provider_payment_id` [SANDBOX].
   - `PAYMENT.CAPTURE.REVERSED`: đơn ⇒ `reversed`, **thu hồi gói** của đơn (`Cancel`), mail Manager.
   - `CUSTOMER.DISPUTE.CREATED`: mail Manager kèm mã giao dịch; không đổi trạng thái.
   - Không tìm được đơn ⇒ `outcome = unmatched`, mail Manager.
5. Trả **200** khi đã ghi nhận (PayPal gửi lại tới 3 ngày nếu không nhận 200).

### 7.5 Trang return / cancel (FE)
- `/{lang}/premium?return=CODE`: gọi capture ⇒ `paid` ⇒ hiệu ứng (P6) ⇒ nút "Trò chuyện với Nàng Tấm". `pending` ⇒ "Đang xác nhận thanh toán…" + hỏi lại `GET /payments/orders/{code}` 3 giây/lần tối đa 2 phút, sau đó báo "PayPal đang xử lý, bạn sẽ nhận email khi xong". `failed` ⇒ thông báo rõ + nút thử lại.
- `?cancelled=CODE` trên trang premium: gọi cancel, báo "Bạn đã huỷ thanh toán".

### 7.6 Lưu ý vận hành PayPal (đã xác minh)
- Phí: 4,4% + phí cố định (0,30 USD) mỗi giao dịch từ nước ngoài.
- Tiền hàng số có thể bị **giữ 7 ngày sau khi đánh dấu đơn "Completed"** trong PayPal, hiếm khi tới 21 ngày (người bán mới hay bị) — Manager vào PayPal → Activity → giao dịch → "Get your money" → "Service or virtual product" → Completed.
- PayPal không hỗ trợ VND ⇒ bán bằng USD. Với người bán Việt Nam, dùng luồng **chuyển trang** (như trên), không dùng nút nhúng.
- Thẻ không cần tài khoản PayPal (guest) cho người bán VN: **chưa xác minh** — không hứa trên giao diện.

---

## 8. Luồng chuyển khoản QR (SePay, MB Bank)

### 8.1 Cấu hình phía SePay (P0, người đứng tên làm)
- Liên kết MB cá nhân qua API (số TK + CCCD + SĐT đăng ký MB + OTP).
- **Cấu trúc mã thanh toán**: tiền tố `VTL`, hậu tố **8–8** ký tự, **chữ và số**. ⇒ SePay tự tách `VTLxxxxxxxx` vào trường `code`.
- Webhook: URL `https://vitale.com.vn/api/v1/payments/sepay/webhook`, sự kiện **Tiền vào**, chọn đúng tài khoản MB, bật **"Chỉ gửi khi có mã thanh toán"** = **tắt** (để Manager thấy cả giao dịch khách ghi sai nội dung), bảo mật **HMAC-SHA256**, bật tự gửi lại, content type `application/json`.

### 8.2 Tạo đơn QR
1. Kiểm đủ điều kiện + `consent`.
2. Có đơn `sepay` `pending` chưa hết hạn của traveler ⇒ trả lại đơn đó. Không thì tạo mới (`VND`, 100000, `expires_at = now + 30 phút`).
3. `qrImageUrl = https://vietqr.app/img?acc={VIETQR_ACCOUNT_NO}&bank=MBBank&amount=100000&des={code}&template=compact` (đã thử: trả 200).
4. FE hiển thị: ảnh QR, ngân hàng **MB Bank**, số TK (nút sao chép), chủ TK, số tiền **100.000 đ**, nội dung **`VTLxxxxxxxx`** (nút sao chép, in đậm), dòng nhắc **"Giữ nguyên nội dung chuyển khoản"**, đồng hồ 30 phút, trạng thái "Đang chờ tiền về…". Hỏi `GET /payments/orders/{code}` mỗi 3 giây khi tab đang hiện (dừng khi `document.hidden`), dừng hẳn khi `paid` hoặc hết 30 phút ⇒ hiện nút **"Tôi đã chuyển khoản — kiểm tra lại"** (hỏi thêm 5 phút) và dòng "Nếu đã trừ tiền mà chưa mở khoá sau 30 phút, gửi phiếu Hỗ trợ tài khoản kèm mã VTL…".

### 8.3 Webhook SePay
1. Đọc **thân gốc** (raw bytes, `EnableBuffering`).
2. Header `X-SePay-Timestamp` (giây Unix) lệch quá **300 giây** so với giờ server ⇒ 401.
3. Tính `expected = "sha256=" + hex_lowercase(HMAC_SHA256(SEPAY_WEBHOOK_SECRET, "{timestamp}.{rawBody}"))`; so với `X-SePay-Signature` bằng `CryptographicOperations.FixedTimeEquals` ⇒ sai ⇒ 401.
4. Parse JSON: `id`, `gateway`, `transactionDate`, `accountNumber`, `code`, `content`, `transferType`, `transferAmount`, `referenceCode`.
5. `transferType != "in"` hoặc `accountNumber != VIETQR_ACCOUNT_NO` ⇒ ghi `ignored`, trả thành công.
6. Ghi `payment_events` (unique `(sepay, id)`); trùng ⇒ trả thành công ngay.
7. Tìm đơn: `code` (in hoa) == `payment_orders.code` và `provider == sepay`. Nếu `code` rỗng ⇒ thử tìm chuỗi `VTL[23456789A-HJKMNP-Z]{8}` trong `content` (in hoa). Không thấy ⇒ `unmatched` + mail Manager.
8. Thấy đơn:
   - `transferAmount >= amount_minor` và đơn `pending`/`expired`/`underpaid` ⇒ `MarkPaidAndGrant` (tiền **thừa** ⇒ ghi chú cho Manager).
   - `transferAmount < amount_minor` ⇒ đơn `underpaid` + mail Manager (không cấp).
   - Đơn đã `paid` (khách chuyển 2 lần) ⇒ event `duplicate_payment` + mail Manager (hoàn tay).
9. Luôn trả **HTTP 200** với thân đúng `{"success": true}` khi đã ghi nhận (kể cả `unmatched`) — SePay coi thân khác là lỗi và gửi lại 7 lần trong ~33 phút. Xử lý phải xong dưới 5 giây (giới hạn của SePay là 30 giây).

### 8.4 Lưu ý vận hành SePay (đã xác minh)
- Gói miễn phí: 50 giao dịch/tháng; vượt thì tính thêm sau.
- Khách sửa nội dung chuyển khoản ⇒ không khớp ⇒ Manager gán tay (P7).
- Tên chủ tài khoản **người khác** sẽ hiện trên app ngân hàng của khách khi quét ⇒ trang QR ghi rõ "Người nhận: <tên> (tài khoản nhận thanh toán của ViTale)".

---

## 9. Lõi dùng chung: `MarkPaidAndGrant`

Một hàm trong `Infrastructure/Services/PaymentService.cs` (adapter dùng EF trực tiếp như `DollOwnershipService`), gọi từ cả PayPal lẫn SePay lẫn Manager:

1. Trong **một transaction**: `UPDATE payment_orders SET status='paid', paid_at=now, paid_amount_minor=@x, provider_payment_id=@ref WHERE id=@id AND status IN ('pending','expired','underpaid')`. 0 dòng ⇒ đã xử lý ⇒ thoát (không cấp lần 2).
2. Tính `start = max(now, ExpiresAt lớn nhất của các gói Active của traveler)`; tạo `PremiumSubscription` `Monthly` với `StartedAt = start`, `ExpiresAt = start + PREMIUM_DAYS`, `PaymentProviderTxnId = provider_payment_id`, `CreatedByAdmin = false`, rồi `Activate`. (Thêm factory `PremiumSubscription.CreatePaid(travelerId, startUtc, days, txnId)` — giữ `CreateMonthly` cũ cho admin.)
3. Ghi `subscription_id` vào đơn. Commit.
4. **Sau commit**: gửi thư biên nhận cho khách + thư Manager (lỗi gửi thư chỉ log, không làm hỏng đơn — giống `RequestsController`).

Test bắt buộc: gọi 2 lần song song cùng đơn ⇒ chỉ 1 gói; mua lần 2 khi còn 10 ngày ⇒ hết hạn = hết hạn cũ + 30 ngày.

---

## 10. Email (EN/VI theo `payment_orders.language`)

- **Biên nhận cho khách** — tiêu đề "ViTale Premium — Payment received (VTL…)" / "ViTale Premium — Đã nhận thanh toán (VTL…)". Nội dung: mã đơn, số tiền + cổng, thời điểm, **Premium có hiệu lực đến** (giờ VN), quyền lợi, **xác nhận khách đã đồng ý bắt đầu dùng ngay**, chính sách hoàn tiền (mục 11.1), cách liên hệ (trang Liên hệ, phiếu "Hỗ trợ tài khoản"). Thư này là "xác nhận trên phương tiện bền vững" theo luật EU.
- **Báo Manager** — tới `PAYMENT_NOTIFY_EMAIL`: đơn mới đã trả; và các ca cần xử lý tay: `unmatched`, `underpaid`, `duplicate_payment`, `refunded`, `reversed`, khiếu nại PayPal. Có link `https://vitale.com.vn/admin/payments?code=VTL…`.
- Không đưa tên do khách tự nhập vào thư (bài học S9).

---

## 11. Chính sách & pháp lý

### 11.1 Chính sách hoàn tiền (đưa vào trang Điều khoản EN/VI + email biên nhận)
- Khách yêu cầu trong **14 ngày** kể từ lúc mua ⇒ hoàn **phần ngày chưa dùng**: `số tiền × (30 − số ngày đã qua) / 30`, làm tròn xuống tới cent / nghìn đồng.
- Sau 14 ngày: không hoàn.
- Luôn hoàn đủ (hoặc mở bù nếu khách muốn): trả tiền mà không mở được Premium do lỗi hệ thống, trả trùng, trả thừa.
- Cách yêu cầu: trang Liên hệ → phiếu **"Hỗ trợ tài khoản"**, ghi mã `VTL…`.
- Manager hoàn tay: PayPal → giao dịch → Refund; QR → chuyển khoản lại từ tài khoản MB. Rồi bấm "Đã hoàn tiền" ở trang admin.

### 11.2 Ô đồng ý trước khi trả (bắt buộc, cả 2 cổng)
EN: "I want my Premium access to start immediately. I understand I can cancel within 14 days and receive a refund for the unused days." · VI: "Tôi muốn dùng Premium ngay. Tôi hiểu rằng có thể huỷ trong 14 ngày và được hoàn tiền cho số ngày chưa dùng."
Cơ sở: Chỉ thị 2011/83/EU — với **dịch vụ**, khách vẫn có quyền huỷ 14 ngày; nếu đã yêu cầu bắt đầu sớm thì trả phần tương ứng đã dùng (Điều 14(3)); người bán phải gửi xác nhận trên phương tiện bền vững (Điều 8(7)). Truy cập chat liên tục nhiều khả năng là "dịch vụ số" (ý kiến AG vụ C-234/25, 26/2/2026, chưa phải phán quyết). Chính sách 11.1 áp dụng cho **mọi** khách nên đáp ứng cả trường hợp này.

### 11.3 Thuế (chỉ để chủ dự án biết, không phải tư vấn pháp lý)
- Nghị định 141/2026/NĐ-CP (29/4/2026, hiệu lực từ 1/1/2026): hộ, cá nhân kinh doanh doanh thu ≤ **1 tỷ đồng/năm** không nộp thuế GTGT và TNCN.
- Hướng dẫn của cơ quan thuế đưa tin 2026 nói nhóm dưới ngưỡng **vẫn thông báo doanh thu thực tế hằng năm** — chưa thấy trong Nghị định 141 ⇒ hỏi chi cục thuế.
- Tiền vào tài khoản MB / PayPal của người khác ⇒ trên giấy tờ là doanh thu của người đó.

### 11.4 Trang `/privacy`
Bổ sung: dữ liệu thanh toán do PayPal / ngân hàng xử lý; ViTale chỉ lưu mã đơn, số tiền, mã giao dịch, thời điểm; không lưu số thẻ.

---

## 12. Nguồn đã xác minh (14/10/2026)

- PayPal Orders v2 (tạo đơn, `payer-action`, capture, hết hạn 3 giờ): developer.paypal.com/api/rest/integration/orders-api/api-use-cases/standard
- PayPal trường `custom_id`, `invoice_id` (duy nhất trong tài khoản), `PayPal-Request-Id`: developer.paypal.com/docs/api/orders/v2/orders-create
- PayPal tên sự kiện webhook: developer.paypal.com/api/rest/webhooks/event-names · xác minh chữ ký + gửi lại 3 ngày: docs.paypal.ai/webhook-integration
- PayPal token, Apps & Credentials, cần tài khoản Business để chạy thật: developer.paypal.com/api/rest
- PayPal VN: tài khoản cá nhân được nhận tiền bán hàng, khuyên dùng tài khoản doanh nghiệp kể cả chưa đăng ký kinh doanh: paypal.com/vn/webapps/mpp/ua/useragreement-full · phí 4,4% + cố định: paypal.com/vn merchant-fees · giữ tiền 7/21 ngày: paypal.com/smarthelp/article/faq3289
- SePay: bảng giá (free 50 GD/tháng) sepay.vn/bang-gia · kết nối MB API docs.sepay.vn/ket-noi-mb-api · mã thanh toán developer.sepay.vn/en/sepay-webhooks/cau-hinh-ma-thanh-toan · HMAC developer.sepay.vn/en/sepay-webhooks/xac-thuc · gửi lại developer.sepay.vn/en/sepay-webhooks/xu-ly-loi · payload + chống trùng developer.sepay.vn/en/sepay-webhooks/tich-hop-webhook · QR developer.sepay.vn/en/tien-ich-khac/tao-qr-code
- Thuế: Nghị định 141/2026/NĐ-CP (xaydungchinhsach.chinhphu.vn), VnExpress "Cơ quan thuế hướng dẫn hộ kinh doanh kê khai nộp thuế từ 2026".
- EU: Chỉ thị 2011/83/EU bản hợp nhất 28/5/2022 (eur-lex) · vụ C-234/25 (William Fry).

---

## 13. Task

Mỗi task: đọc file liệt kê trước khi sửa; 1 commit trên `main` (author `AllainDev <blablovcl@gmail.com>`); chạy `scripts/verify.ps1` + kiểm chứng riêng của task; không push. Effort: L ≤ 2 giờ, M ≤ 1 ngày, H > 1 ngày.

### P0 · Tạo tài khoản & cấu hình (người đứng tên + chủ dự án, không code) — làm ngay
Theo `docs/v4/11-HUONG-DAN-NGUOI-DUNG-TEN.md`. Đầu ra: PayPal sandbox app (Client ID/Secret), sau này live app; Webhook ID; SePay đã liên kết MB, mã thanh toán `VTL` 8–8, khoá HMAC. Chủ dự án nhập vào Cloud Run, **không dán vào chat/commit**.

### P1 · Dữ liệu + lõi cấp Premium · Effort **M** · migration
- Tạo entity `PaymentOrder`, `PaymentEvent` (Domain), cấu hình trong `ApplicationDbContext`, migration `AddPayments` (`dotnet ef migrations add AddPayments --project Infrastructure --startup-project WebApi`).
- `PremiumSubscription.CreatePaid(...)`; `PaymentService` với `CreateOrderAsync`, `MarkPaidAndGrantAsync` (mục 9), `PaymentEligibility`.
- Đọc cấu hình mục 5 (lớp `PaymentOptions`, bind 1 lần).
- Test (Application.Tests / IntegrationTests với `PostgresFixture` sẵn có): song song 2 lần ⇒ 1 gói; cộng dồn; người có búp bê ⇒ không đủ điều kiện; email chưa xác minh ⇒ không đủ điều kiện.

### P2 · PayPal · Effort **H**
- `Infrastructure/Services/Payments/PayPalClient.cs` (token, create, capture, get order, verify webhook) — `HttpClient` qua factory, **không** thêm SDK của PayPal (giữ ít phụ thuộc). Interface `IPayPalClient` để test thay bằng bản giả.
- `WebApi/Controllers/PaymentsController.cs` (offer, paypal/orders, capture, cancel, orders/{code}, unseen, seen) và `PaymentWebhooksController.cs` (2 webhook).
- Test: tạo đơn gửi đúng JSON (so khớp mẫu 7.2); capture `COMPLETED` đúng tiền ⇒ paid; sai tiền ⇒ không paid; capture 422 ⇒ GET order ⇒ xử lý đúng; webhook chữ ký sai ⇒ 400, không ghi; webhook trùng ⇒ 1 lần; `APPROVED` ⇒ tự capture; `REVERSED` ⇒ thu hồi gói.
- Kiểm tay trên **sandbox** (tài khoản người mua sandbox): mua thành công, huỷ, đóng tab sau khi duyệt (phải vẫn paid nhờ webhook), hoàn tiền từ dashboard sandbox ⇒ đơn `refunded`. Ghi kết quả các chỗ [SANDBOX] vào `docs/v4/FINDINGS.md`.

### P3 · Chuyển khoản QR (SePay) · Effort **M**
- Endpoint `vietqr/orders`, webhook SePay (mục 8.3).
- Test: HMAC đúng/sai/quá 300 giây; trả đúng `{"success": true}`; trùng `id`; thiếu tiền ⇒ `underpaid`; thừa ⇒ paid + ghi chú; chuyển 2 lần ⇒ `duplicate_payment`; `code` rỗng nhưng nội dung có mã ⇒ khớp; không mã ⇒ `unmatched`; tài khoản khác ⇒ `ignored`.
- Kiểm tay bằng **SePay Test mode** (giả lập giao dịch), rồi 1 giao dịch thật 100.000 đ (Manager hoàn lại sau).

### P4 · Email + "Búp bê của tôi" + quota · Effort **M**
- 2 thư mục 10 trong `IEmailService`/`SmtpEmailService` (EN/VI, không chèn chữ do khách nhập).
- `MyDollsResponse` thêm `onlinePass: { productId, status: "active"|"expired", expiresAt } | null` — lấy gói `CreatedByAdmin == false && PaymentProviderTxnId != null` mới nhất; `productId` = búp bê Nàng Tấm (sản phẩm búp bê duy nhất đang bán — tra theo cấu hình/slug hiện có, không viết cứng Guid). Không ảnh hưởng `SetActiveAsync` / `DOLL_NOT_OWNED`.
- Test: có gói online ⇒ `onlinePass.active`; hết hạn ⇒ `expired`; có búp bê QR ⇒ vẫn trả búp bê QR như cũ.

### P5 · Giao diện mua · Effort **H**
- Trang `/{lang}/premium`: lợi ích (đọc số câu/ngày từ `GET /chat/quota` hoặc `offer`, không viết cứng), giá 2 cổng, ô đồng ý 11.2 (bắt buộc), 2 nút. Theo `reason` của `offer`: chưa đăng nhập ⇒ nút "Đăng nhập để mua" (`returnTo` về trang này); email chưa xác minh ⇒ hướng dẫn + nút gửi lại email (T5); có búp bê ⇒ "Bạn đã có búp bê — Premium vĩnh viễn"; đang có Premium online ⇒ "Còn đến <ngày> — mua thêm để cộng 30 ngày".
- Trạng thái `?return=` (7.5) và `?qr=` (8.2) trong cùng màn `premium`.
- Sau đăng nhập, gọi `GET /payments/orders/unseen` ⇒ có ⇒ chiếu hiệu ứng rồi `POST seen`.
- `QuotaExhaustedModal` / `GuestLockOverlay`: nút "Upgrade to Premium" ⇒ `/{lang}/premium`.
- "Búp bê của tôi": thẻ online theo D6.
- Song ngữ đầy đủ EN/VI trong `lib/locales`; không trộn ngôn ngữ (luật dự án); lỗi theo bộ thông báo T5 (lỗi người dùng nói rõ, lỗi hệ thống câu chung).
- Ẩn toàn bộ khi `offer.enabled == false`.
- Test Jest: các nhánh `reason`; ô đồng ý chưa tick ⇒ nút mua bị khoá; trang QR dừng hỏi khi `paid`.

### P6 · Hiệu ứng mở khoá & chúc mừng · Effort **M** · **có bước duyệt**
- Bước 1 (DỪNG chờ duyệt): làm bản xem thử chạy được (trang dev hoặc video ngắn) theo hướng: thẻ búp bê Nàng Tấm hiện lên → dấu "đã mở khoá" đóng xuống → cánh hoa sen/giấy dó rơi nhẹ → chữ "Chúc mừng! / Congratulations!" + dòng phụ (QR: "Búp bê của bạn đã được mở khoá"; online: "Premium đến <ngày>") → nút "Trò chuyện với Nàng Tấm". Tông màu theo bảng màu hiện tại (giấy dó, hồng búp bê), mượt, tắt chuyển động khi `prefers-reduced-motion`, ≤ 4 giây, chạm để bỏ qua.
- Bước 2: thay `UnlockCelebration` dùng ở `ScanClient` và ở trang return / QR / unseen. Không thêm thư viện animation mới nếu CSS/`framer-motion` (nếu đã có trong `package.json`) làm được — kiểm `package.json` trước.

### P7 · Trang Manager "Thanh toán" · Effort **M**
- `/admin/payments` (vai trò `Manager`): bảng đơn (lọc trạng thái, cổng, ngày, tìm mã/email; phân trang như các trang admin khác); tab **"Giao dịch chưa khớp"** (`payment_events` outcome `unmatched`/`underpaid`/`duplicate_payment` chưa `resolved`).
- Hành động (mọi hành động đều ghi `StaffAuditActions` mới `payment.manual_grant`, `payment.mark_refunded`, `payment.resolve_event`):
  - **Gán giao dịch cho đơn / kích hoạt tay** (nhập mã `VTL…` hoặc email) ⇒ `MarkPaidAndGrant`.
  - **Đánh dấu đã hoàn tiền** (sau khi Manager đã hoàn ở PayPal/MB) + tuỳ chọn "Thu hồi Premium của đơn này" + ghi chú bắt buộc; hiện số tiền hoàn đề xuất theo 11.1.
  - **Đánh dấu đã xử lý** cho giao dịch chưa khớp.
- Thêm vào `adminNav.ts` + test `adminNav`.
- Dashboard Manager: ô "Doanh thu tháng này" (USD và VND tách riêng, chỉ đơn `paid`).

### P8 · Văn bản pháp lý · Effort **L**
- Trang điều khoản/thanh toán EN/VI: chính sách 11.1, ô 11.2, liên hệ. `/privacy` thêm 11.4. Link từ trang premium và email.

### P9 · Bật thật · Effort **L** (chủ dự án + agent)
1. Toàn bộ P1–P8 đã qua sandbox/test mode.
2. Tạo nhánh Neon ⇒ chạy migration `AddPayments` trên production.
3. Đặt biến live (`PAYPAL_ENV=live`, live Client ID/Secret, live Webhook ID trỏ `https://vitale.com.vn/api/v1/payments/paypal/webhook`), SePay webhook thật, `PAYMENTS_ENABLED=false` ⇒ deploy BE ⇒ FE.
4. Bật `PAYMENTS_ENABLED=true`. Chủ dự án mua thật 1 lần mỗi cổng (4,99 USD; 100.000 đ) ⇒ kiểm: Premium +30 ngày, 2 email, trang Manager ⇒ Manager hoàn lại cả 2 ⇒ kiểm `refunded`.
5. Theo dõi 7 ngày đầu: tab "Giao dịch chưa khớp", tiền bị giữ ở PayPal.

### Thứ tự
```
P0 (ngay, song song) ─────────────────────────────┐
Đợt 1–2 bảo mật xong ─► P1 ─► P2 ─► P3 ─► P4 ─► P5 ─► P6(duyệt) ─► P7 ─► P8 ─► P9
                                         C1, C2 (mục 14) làm trước P5 vì cùng đụng ChatContext
```

---

## 14. Hai lỗi chat (chủ dự án báo 14/10)

### C1 · Mỗi câu hỏi trừ **đúng 1 lượt** · Effort **M** · không migration · **đã chốt 14/10** (thay quyết định 12/10 "mỗi câu ≥ 1 lượt")

**Nguyên nhân lỗi "xuống còn 3 câu"**: `ChatQuotaService` tính lượt theo token — giữ chỗ `CHAT_TOKENS_PER_QUESTION` (5000) token/câu, rồi `RecordTokensAsync` trừ thêm phần vượt (`_quota.AdjustAsync(..., tokens - ReservedTokens, 0)`); `Compute` quy đổi `ceil((limit × 5000 − tokens_used) / 5000)`. MiniMax bị ép `max_tokens ≥ 1200` (`MiniMaxChatProvider` dòng ~236) + lịch sử 6 tin + prompt hệ thống ⇒ một lượt hỏi dễ vượt 10.000 token ⇒ trừ 2–3 lượt.

**Quy tắc mới (bắt buộc đúng)**:
- Lượt = **số câu hỏi đã gửi thành công** trong cửa sổ 24 giờ (`chat_quota_usage.daily_count`). Không quy đổi token.
- Chặn cứng: câu thứ `limit + 1` bị từ chối (`403 CHAT_DAILY_LIMIT_REACHED`, giữ nguyên mã lỗi và `details`).
- Câu lỗi (provider lỗi, khách huỷ trước khi có chữ) ⇒ trả lại lượt (giữ hành vi `RefundAsync` hiện có: `daily_count − 1`).
- Token vẫn được ghi: `tokens_used` (thống kê) và **ngân sách toàn hệ thống** `chat_daily_usage` (`CHAT_GLOBAL_DAILY_TOKENS`) — không đổi.
- Độ dài trả lời vẫn bị chặn bởi `MaxTokens` hiện có (800/600, MiniMax nâng tối thiểu 1200) — không đổi.

**Sửa (đúng các file này)**:
1. `backend/Infrastructure/Repositories/ChatQuotaUsageRepository.cs` — `TryReserveAsync`: điều kiện `WHERE` đổi từ `chat_quota_usage.tokens_used < {limitTokens}` thành `chat_quota_usage.daily_count < {limitQuestions}` (vẫn giữ 2 điều kiện cửa sổ hết hạn). Đổi tham số `limitTokens` → `limitQuestions`; cập nhật interface `IChatQuotaUsageRepository`. Xoá chú thích `ponytail:` về "câu cuối có thể vượt" (không còn đúng).
2. `backend/Infrastructure/Services/ChatQuotaService.cs`:
   - `BeginAsync`: gọi `TryReserveAsync(traveler.Id, _tokensPerQuestion, limit, now, _window, ct)` (đối số thứ 3 là **số câu**).
   - `RecordTokensAsync`: **bỏ** dòng `if (tokens > ticket.ReservedTokens) await _quota.AdjustAsync(...)`; thay bằng ghi token thật để thống kê: `await _quota.AdjustAsync(ticket.TravelerId, tokens - ticket.ReservedTokens, 0, ct)` **chỉ khi** `tokens != ticket.ReservedTokens` (cho phép âm — GREATEST(0, …) đã có) — `tokens_used` không còn ảnh hưởng lượt. Giữ dòng ngân sách toàn hệ thống.
   - `Compute(usage, limit, now)`: `used = min(limit, usage.DailyCount)`, `remaining = limit − used` (cửa sổ hết hạn ⇒ `remaining = limit`, `used = 0`, `resetAt = null` như cũ).
   - Sửa chú thích đầu file (dòng 15–17) cho đúng quy tắc mới.
3. `CHAT_TOKENS_PER_QUESTION` vẫn dùng làm mức giữ chỗ cho thống kê — giữ trong `.env.example`, sửa chú thích "chỉ để thống kê, không quyết định lượt".
4. `docs/v3/00-DECISIONS.md`: **không sửa** (luật dự án: không đổi tài liệu cũ); ghi quyết định mới vào `docs/v4/10-THANH-TOAN-PREMIUM.md` mục này là đủ.

**Kiểm chứng**:
- Test (thêm vào bộ test của `ChatQuotaService`/repository, dùng `PostgresFixture`): tài khoản thường gửi 5 câu, mỗi câu `RecordTokensAsync` với 15.000 token ⇒ câu 6 bị `CHAT_DAILY_LIMIT_REACHED`; sau câu 1, `GetStatusAsync` trả `remaining = 4`, `used = 1`; `RefundAsync` ⇒ `remaining` tăng lại 1; cửa sổ 24 giờ hết ⇒ `remaining = 5`; Premium (`limit = CHAT_PREMIUM_DAILY_LIMIT`) đếm tương tự.
- Tay: hỏi 1 câu dài ⇒ đồng hồ lượt hiện **4/5**.
- Cũng kiểm biến thật trên Cloud Run: `gcloud run services describe vitale-api --region asia-southeast1 --format=yaml | grep -A1 "name: CHAT_"` ⇒ `CHAT_MEMBER_DAILY_LIMIT` phải là 5 (khác ⇒ báo chủ dự án).

### C2 · Câu hỏi gõ khi chưa đăng nhập ⇒ sau đăng nhập hiện thẻ "Hỏi Nàng Tấm" (1 chạm) · Effort **M** · chỉ frontend · **đã chốt 14/10**

**Nguyên nhân lỗi "không có giọng, chữ chạy nhanh"** (đã đọc code): `CompanionInput.handleSend` lưu câu vào `sessionStorage` (`lib/pendingChat.ts`, hạn 30 phút) rồi `window.location.assign` sang trang đăng nhập. Quay lại, effect trong `context/ChatContext.tsx` (khối "V3-08: sau đăng nhập, gửi 1 lần câu hỏi đã lưu", ~dòng 624–632) **tự gửi ngay** khi `quota.mode` đổi sang `member_trial`/`premium`. Trang vừa tải lại chưa có thao tác nào ⇒ trình duyệt chặn phát âm thanh ⇒ `lib/tts.ts` `playUntilEnd` bị từ chối ⇒ `pump` đặt `l.blocked = true` ⇒ thôi đọc **và** `revealLimit` trả `null` ⇒ chữ hiện hết theo tốc độ stream.

**Quy tắc mới (đã chốt)**:
- Không tự gửi nữa. Quay lại trang Nàng Tấm sau khi đăng nhập ⇒ hiện **thẻ câu hỏi chờ** ngay trên ô nhập: "Câu hỏi của bạn: “…”" + nút **[Hỏi Nàng Tấm]** / **[Ask Nàng Tấm]** + nút **[Bỏ]** / **[Dismiss]**. Bấm Hỏi = thao tác người dùng (giống bấm Gửi thường) ⇒ giọng phát được, chữ chạy theo giọng.
- Câu chờ lưu ở **`localStorage`**, giữ **24 giờ** — còn nguyên khi đóng tab / tắt máy.

**Sửa (đúng các file này)**:
1. `frontend/src/lib/pendingChat.ts`: đổi sang `localStorage`, cùng key `vitale:pendingChat`, dữ liệu `{ text, createdAt }`, `TTL_MS = 24 * 60 * 60 * 1000`. Giữ 3 hàm `savePendingChat`, `getPendingChat`, `clearPendingChat`; thêm `subscribePendingChat(cb: () => void): () => void` (nghe sự kiện `storage` của `window` với `key === 'vitale:pendingChat'`). `getPendingChat` đọc thêm key cũ trong `sessionStorage` 1 lần: có ⇒ chuyển sang `localStorage` rồi xoá bản cũ. Mọi truy cập bọc `try/catch` (chế độ riêng tư).
2. `frontend/src/context/ChatContext.tsx`:
   - **Xoá** effect tự gửi (khối V3-08 nói trên).
   - Thêm state `pendingQuestion: string | null` đưa ra context: cập nhật khi mount, khi `quota.mode` đổi, và qua `subscribePendingChat`.
   - Thêm `askPendingQuestion(): Promise<void>`: lấy text ⇒ `clearPendingChat()` ⇒ `const ok = await sendMessage(text)`; `ok === false` ⇒ `savePendingChat(text)` (giữ lại để thử sau) — lỗi đã được `sendMessage` hiển thị như hiện tại (modal hết lượt, xác minh email…).
   - Thêm `dismissPendingQuestion()`: `clearPendingChat()` + ẩn thẻ.
   - `sendMessage` đổi kiểu trả về thành `Promise<boolean>`: `true` khi server đã nhận câu hỏi (stream bắt đầu hoặc trả lời xong), `false` khi bị chặn trước đó (rỗng, đang bận, lỗi 4xx/5xx, mất mạng). Sửa mọi chỗ gọi cho đúng kiểu (không đổi hành vi).
3. `frontend/src/components/Chat/PendingQuestionCard.tsx` (mới): thẻ như mô tả; hiện tối đa 200 ký tự (dài hơn ⇒ "…"); 2 nút cao ≥ 44 px; chuỗi EN/VI trong `lib/locales` (`chat.pending.title`, `chat.pending.ask`, `chat.pending.dismiss`); `aria-live="polite"`. Đặt ở chỗ đang render ô nhập của màn Nàng Tấm (`CompanionChatOverlay` / `CompanionPanel` — đọc file để chọn đúng chỗ), **chỉ** hiện khi `pendingQuestion` có và `quota.mode` là `member_trial` hoặc `premium`.
4. Khách **chưa** đăng nhập quay lại màn chat mà còn câu chờ ⇒ **điền sẵn** vào ô nhập (`CompanionInput` prop `initialValue` đã có), không hiện thẻ.
5. `frontend/src/components/Canvas.tsx` (khối `onLogout`): thay `sessionStorage.removeItem('vitale:pendingChat')` bằng `clearPendingChat()`.
6. Không đổi `CompanionInput.handleSend` ngoài việc vẫn gọi `savePendingChat` (giờ ghi `localStorage`).

**Các ca ngách (đã chốt cách xử lý)**:

| # | Tình huống | Kết quả mong đợi |
|---|---|---|
| 1 | Gõ câu, đóng tab / tắt máy, quay lại đăng nhập trong 24 giờ | Thẻ hiện, bấm Hỏi được |
| 2 | Đăng ký mới ⇒ mở link xác minh email ở tab khác ⇒ đăng nhập | Thẻ hiện |
| 3 | Đăng nhập Google / Facebook (cùng tab) | Thẻ hiện |
| 4 | Tài khoản chưa xác minh email bấm Hỏi | Thông báo xác minh (T5); câu **được giữ lại** |
| 5 | Đăng nhập xong nhưng hết lượt, bấm Hỏi | Modal hết lượt + nút Premium; câu **được giữ lại**, không trừ lượt |
| 6 | Máy dùng chung | Không bao giờ tự gửi; đăng xuất ⇒ câu chờ bị xoá |
| 7 | Mở 2 tab | Bấm Hỏi ở tab A ⇒ thẻ ở tab B biến mất (sự kiện `storage`), không gửi 2 lần |
| 8 | Mất mạng / AI lỗi khi bấm Hỏi | Báo lỗi như hiện tại; câu được giữ lại, thẻ hiện lại |
| 9 | Khách gõ rồi không đăng nhập, quay lại màn chat | Câu điền sẵn trong ô nhập |
| 10 | Đổi ngôn ngữ trang trước khi bấm Hỏi | Hỏi bằng ngôn ngữ trang lúc bấm |
| 11 | Trình duyệt chặn lưu trữ | Không lưu được; sau đăng nhập ô nhập trống, không lỗi |
| 12 | Quá 24 giờ | Câu chờ bị xoá lặng lẽ, không hiện thẻ |
| 13 | Đang có câu chờ, khách tự gõ câu khác và Gửi | Gửi câu mới bình thường; thẻ câu chờ vẫn còn tới khi bấm Hỏi hoặc Bỏ |

**Kiểm chứng**:
- Jest `lib/__tests__/pendingChat.test.ts`: lưu/đọc; quá 24 giờ ⇒ `null` và key bị xoá; chuyển key cũ từ `sessionStorage`; `subscribePendingChat` gọi callback khi có sự kiện `storage` đúng key; chế độ riêng tư (setItem ném lỗi) không làm vỡ.
- Jest cho `PendingQuestionCard` + `ChatContext`: không tự gửi khi `quota.mode` đổi; bấm Hỏi ⇒ `sendMessage` được gọi 1 lần; `sendMessage` trả `false` ⇒ câu được lưu lại.
- Playwright (thêm vào `frontend/e2e/chat-guest.spec.ts` hoặc file mới cùng thư mục): khách gõ câu ⇒ bị chuyển sang đăng nhập ⇒ đăng nhập `dev@vitale.vn` ⇒ về trang Nàng Tấm thấy thẻ ⇒ bấm Hỏi ⇒ có request `/api/v1/chat/tts` và chữ **không** hiện hết trong 1 giây đầu.
- Tay trên iPhone Safari và Chrome Android: các ca 1, 5, 7.

---

## 15. Trạng thái câu hỏi

Không còn câu chặn. C1, C2 đã chốt 14/10/2026 (theo đề xuất). C1 và C2 làm trước P5 vì cùng đụng `ChatContext`; có thể làm ngay, không phụ thuộc thanh toán.
