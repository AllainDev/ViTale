# TASK-V4-16 — Thanh toán P3: chuyển khoản QR (VietQR + webhook SePay, MB Bank)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-15 (controller, rate limit, cách ghi `payment_events`) |
| Effort | M |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P3 |
| Skill | `backend-patterns`, `security-review`, `csharp-testing` |

**Đặc tả gốc**: `10-THANH-TOAN-PREMIUM.md` mục 6, 8.1–8.4, 9. Header, công thức HMAC, chuỗi trả về `{"success": true}`, regex mã **phải đúng như ở đó**.

## 1. Mục tiêu (kiểm được)
1. `POST /api/v1/payments/vietqr/orders` ⇒ `{ code, amount: 100000, bankName: "MB Bank", accountNo, accountName, content: code, qrImageUrl, expiresAt }`; khách còn đơn `sepay` `pending` chưa hết hạn ⇒ trả lại đúng đơn đó.
2. `POST /api/v1/payments/sepay/webhook`: HMAC sai hoặc lệch giờ > 300 giây ⇒ `401`; đúng ⇒ luôn `200` với thân **đúng** `{"success": true}` sau khi đã ghi nhận.
3. Khớp mã + số tiền đúng 8.3 bước 5–8 (ignored / unmatched / underpaid / paid / duplicate_payment; tiền về muộn sau `expired` vẫn `paid`).
4. Gửi lặp cùng `id` ⇒ xử lý 1 lần.

## 2. Hiện trạng (đã xác minh)
- Sau V4-15: `PaymentsController`, `PaymentWebhooksController`, `PaymentService.MarkPaidAndGrantAsync`, cách ghi event `outcome = null` trước rồi cập nhật.
- `PaymentOptions`: `SepayWebhookSecret`, `VietQrBank` (`MBBank`), `VietQrAccountNo`, `VietQrAccountName`, `PriceVnd`.
- Ảnh QR: `https://vietqr.app/img?acc={acc}&bank=MBBank&amount=100000&des={code}&template=compact` (đã thử 14/10: 200). FE chỉ hiện ảnh từ URL này — backend **không** tải ảnh.

## 3. Phạm vi file
`PaymentsController.cs` (thêm `vietqr/orders`), `PaymentWebhooksController.cs` (thêm `sepay/webhook`), `PaymentService.cs` (thêm `HandleSepayAsync`), TẠO `backend/Infrastructure/Services/Payments/SepaySignature.cs`, TẠO `backend/WebApi.IntegrationTests/SepayPaymentTests.cs`, `docs/v4/PROGRESS.md`.

## 4. Các bước
1. **`vietqr/orders`**: điều kiện + `consent` + `language` y như PayPal (V4-15 bước 4). Tìm đơn `provider='sepay' AND status='pending' AND expires_at > now()` của traveler ⇒ có ⇒ trả lại. Không ⇒ `CreateOrderAsync(..., "sepay", ...)`. `qrImageUrl` dựng bằng `Uri.EscapeDataString` cho từng tham số. `bankName` cố định `"MB Bank"` (chuỗi hiển thị).
2. **`SepaySignature.IsValid(string? signatureHeader, string? timestampHeader, byte[] rawBody, string secret, DateTimeOffset now)`**: `timestamp` không phải số hoặc `|now − ts| > 300` ⇒ false; `expected = "sha256=" + Convert.ToHexString(HMACSHA256(secret_utf8, utf8("{ts}.") + rawBody)).ToLowerInvariant()`; so bằng `CryptographicOperations.FixedTimeEquals` trên byte UTF-8 (khác độ dài ⇒ false). Không `Trim`, không đổi hoa/thường header ngoài việc so đúng chuỗi.
3. **Webhook** `[AllowAnonymous] POST api/v1/payments/sepay/webhook`: `EnableBuffering`, đọc **byte gốc**; `!IsValid` ⇒ `401` (thân rỗng), log Warning không kèm thân. Parse JSON (thiếu `id` ⇒ `400`). Gọi `PaymentService.HandleSepayAsync(payload, rawJson)`; trả `Content("{\"success\": true}", "application/json")` với `200`.
4. **`HandleSepayAsync`** đúng 8.3 bước 5–8:
   - `transferType != "in"` hoặc `accountNumber != VietQrAccountNo` ⇒ ghi event `ignored`.
   - Ghi event (`provider="sepay"`, `provider_event_id = id.ToString()`, `event_type = "transfer_in"`, `amount_minor = transferAmount`, `currency = "VND"`, `payload`, `outcome = null`); trùng và `outcome` khác null ⇒ thoát; trùng và `outcome` null ⇒ xử lý lại.
   - Tìm đơn: `code.Trim().ToUpperInvariant()` khớp `payment_orders.code` + `provider='sepay'`; `code` rỗng ⇒ `Regex.Match(content.ToUpperInvariant(), "VTL[23456789A-HJKMNP-Z]{8}")`. Không thấy ⇒ `unmatched`.
   - `transferAmount >= amount_minor` và đơn `pending`/`expired`/`underpaid` ⇒ `MarkPaidAndGrantAsync(order.Id, transferAmount, id.ToString(), transferAmount > amount_minor ? $"Thừa {transferAmount - amount_minor} đ" : null)` ⇒ `processed`.
   - `transferAmount < amount_minor` và đơn chưa `paid` ⇒ `UPDATE … SET status='underpaid', paid_amount_minor = {x} WHERE id=… AND status IN ('pending','expired')` ⇒ `underpaid`.
   - Đơn đã `paid`/`refunded`/`reversed` ⇒ `duplicate_payment`.
   - Thư Manager cho `unmatched`/`underpaid`/`duplicate_payment` ⇒ để `// P4: thư Manager`.
   - Lỗi bất ngờ ⇒ để nổi lên ⇒ `500` (SePay gửi lại; event `outcome` vẫn null ⇒ lần sau xử lý lại).
5. Không thêm luật rate limit riêng cho webhook.

## 5. Test (`SepayPaymentTests.cs`; hàm trợ giúp ký thân bằng secret test)
1. `SepaySignature`: đúng ⇒ true; sai 1 ký tự ⇒ false; lệch 301 giây ⇒ false; thân khác 1 byte ⇒ false; header thiếu ⇒ false.
2. Webhook chữ ký sai ⇒ 401, `payment_events` rỗng.
3. Đúng + đơn khớp + 100000 ⇒ 200, thân **chính xác** `{"success": true}`, đơn `paid`, có gói.
4. Gửi lại cùng `id` ⇒ 200, vẫn 1 gói.
5. 90000 ⇒ `underpaid`, không gói; sau đó chuyển thêm giao dịch `id` khác 100000 cùng mã ⇒ `paid`.
6. 120000 ⇒ `paid`, `manager_note` chứa "Thừa 20000".
7. Chuyển 2 lần đủ tiền (2 `id`) ⇒ lần 2 `duplicate_payment`, vẫn 1 gói.
8. `code` rỗng, `content` = `"chuyen tien vtl…(mã) cam on"` ⇒ khớp.
9. Không mã ⇒ `unmatched`, 200.
10. `accountNumber` khác ⇒ `ignored`; `transferType = "out"` ⇒ `ignored`.
11. Đơn đã `expired` (tạo đơn, lùi `expires_at`) + tiền về ⇒ `paid`.
12. `POST vietqr/orders` 2 lần liền ⇒ cùng `code`; sau khi đơn hết hạn ⇒ mã mới.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~Sepay"` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
Sau khi người đứng tên làm xong phần SePay ở `11-HUONG-DAN-NGUOI-DUNG-TEN.md` và đặt `SEPAY_WEBHOOK_SECRET`, `VIETQR_ACCOUNT_NO`, `VIETQR_ACCOUNT_NAME` trên Cloud Run: dùng chức năng **giả lập giao dịch** của SePay (Test mode) gửi 1 giao dịch nội dung `VTL…` của 1 đơn thật tạo bằng tài khoản trong `PAYMENTS_TEST_EMAILS` ⇒ đơn `paid`. Rồi 1 giao dịch thật 100.000 đ (người đứng tên chuyển trả lại sau). Báo agent kết quả.

## 8. Commit
`feat(payments): V4-16 chuyển khoản QR MB Bank qua webhook SePay (HMAC, chống trùng, khớp mã)`
