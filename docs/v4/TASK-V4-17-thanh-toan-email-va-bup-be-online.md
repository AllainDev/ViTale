# TASK-V4-17 — Thanh toán P4: thư biên nhận + thư Manager, "Búp bê của tôi" hiện bản online

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-16 |
| Effort | M |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P4 |
| Skill | `backend-patterns`, `csharp-testing` |

**Đặc tả gốc**: `10-THANH-TOAN-PREMIUM.md` mục 1 (D6, D10), 9 bước 4, 10, 11.1, 11.2.

## 1. Mục tiêu (kiểm được)
1. Sau `MarkPaidAndGrantAsync` thành công (mọi đường: PayPal, SePay, Manager kích hoạt tay): khách nhận **thư biên nhận** (EN/VI theo `payment_orders.language`) tới email tài khoản; Manager nhận thư "đơn mới đã trả". Gửi lỗi ⇒ chỉ log, đơn vẫn `paid`.
2. Các ca cần xử lý tay (`unmatched`, `underpaid`, `duplicate_payment`, `refunded`, `reversed`, `CUSTOMER.DISPUTE.CREATED`) ⇒ thư Manager tới `PaymentOptions.NotifyEmail`, có link `{FrontendUrl}/admin/payments?code=VTL…` (không mã ⇒ link `/admin/payments?tab=unmatched`).
3. `GET` "búp bê của tôi" (endpoint hiện trả `MyDollsResponse`) có thêm `onlinePass: { productId, status: "active" | "expired", expiresAt } | null`. **Không** thêm truy vấn vào `DollOwnershipService.GetMineAsync` (hàm này chạy ở mỗi câu chat qua `ChatQuotaService.IsPremiumAsync`).
4. Không thư nào chứa chữ do khách tự nhập (tên, nội dung chuyển khoản).

## 2. Hiện trạng (đã xác minh)
- `backend/Application/DTOs/Dolls/OwnedDollDtos.cs`: `public sealed record MyDollsResponse(Guid? ActiveDollId, IReadOnlyList<OwnedDollDto> Dolls);`.
- `DollOwnershipService.GetMineAsync` (dòng ~129) chỉ đọc `DollTokens`. `ChatQuotaService.IsPremiumAsync` gọi nó mỗi lần tính lượt.
- Búp bê Nàng Tấm: sản phẩm slug `"nang-tam"` (`DatabaseSeeder.cs` ~dòng 562).
- `SmtpEmailService`: mẫu thư đọc từ `Infrastructure/Templates/Emails/*.html`, thay `{{…}}`, `Enc()` = HtmlEncode; thư Manager phiếu yêu cầu dùng `REQUESTS_NOTIFY_EMAIL` và `FrontendUrl` (dòng ~135–150) — làm theo đúng mẫu đó.
- Sau V4-13: các hàm thư khách không còn tham số tên.
- Các chỗ `// P4: …` do V4-14/15/16 để lại.

## 3. Phạm vi file
TẠO `Infrastructure/Templates/Emails/PaymentReceipt.en.html`, `PaymentReceipt.vi.html`, `PaymentManagerNotify.html` (kiểm `.csproj` có copy thư mục Templates ra output — file mới cùng thư mục là đủ); `IEmailService.cs`, `SmtpEmailService.cs` (+ mọi bản giả `IEmailService` trong test); `PaymentService.cs`; `PaymentWebhooksController.cs` (thay chỗ `// P4`); `OwnedDollDtos.cs`; `backend/WebApi/Controllers/MeController.cs` (`[HttpGet("dolls")]`, ~dòng 137); TẠO `backend/WebApi.IntegrationTests/PaymentEmailTests.cs`; `docs/v4/PROGRESS.md`.

## 4. Các bước
1. **Mẫu thư biên nhận** (giữ khung HTML + màu như `RequestReceived.*.html`): tiêu đề đặt trong code (mục 10). Thân có: `{{Code}}`, `{{Amount}}` (`4.99 USD` / `100.000 đ`), `{{Gateway}}` (`PayPal` / `Chuyển khoản MB Bank` — EN `Bank transfer (MB Bank)`), `{{PaidAt}}` và `{{PremiumUntil}}` (giờ Việt Nam, `dd/MM/yyyy HH:mm` + " (GMT+7)"), quyền lợi (1 câu: "Chat with Nàng Tấm at the Premium daily limit" / "Trò chuyện với Nàng Tấm theo giới hạn Premium mỗi ngày"), câu xác nhận đồng ý (nguyên văn 11.2 EN/VI, mở đầu "You confirmed: …" / "Bạn đã xác nhận: …"), chính sách hoàn tiền 11.1 (3 gạch đầu dòng), cách liên hệ (link `{{FrontendUrl}}/{lang}/contact`, phiếu "Account support" / "Hỗ trợ tài khoản", ghi mã đơn). Không chào bằng tên.
2. **Mẫu thư Manager** (tiếng Việt, 1 mẫu): `{{Title}}`, `{{Lines}}` (danh sách `<li>` — mỗi dòng đã `Enc`), `{{AdminUrl}}`.
3. **`IEmailService`**: `Task<bool> SendPaymentReceiptAsync(string toEmail, string language, string code, string amount, string gateway, DateTime paidAtUtc, DateTime premiumUntilUtc, CancellationToken ct = default)`; `Task<bool> SendPaymentManagerNotifyAsync(string title, IReadOnlyList<string> lines, string adminPath, CancellationToken ct = default)` (gửi tới `PAYMENT_NOTIFY_EMAIL` ⇒ dự phòng `REQUESTS_NOTIFY_EMAIL` ⇒ dự phòng như hàm phiếu hiện có). Tiêu đề biên nhận: EN `ViTale Premium — Payment received ({code})`, VI `ViTale Premium — Đã nhận thanh toán ({code})`; Manager: `[ViTale] {title}`.
4. **`PaymentService`**: sau commit trong `MarkPaidAndGrantAsync` (chỉ khi trả `true`): lấy email tài khoản (`account_id` của đơn) ⇒ `SendPaymentReceiptAsync` + `SendPaymentManagerNotifyAsync("Đơn {code} đã thanh toán", [cổng, số tiền, email khách, Premium đến], "/admin/payments?code={code}")`; bọc `try/catch` ⇒ log Error (không email trong log).
5. Thay các chỗ `// P4` ở webhook/PaymentService bằng `SendPaymentManagerNotifyAsync` với tiêu đề: `Giao dịch chưa khớp` (`unmatched`: số tiền, nội dung CK **chỉ** ghi trong trang admin, **không** đưa vào thư — thư chỉ ghi "Xem chi tiết ở trang Thanh toán"), `Thiếu tiền {code}`, `Chuyển trùng {code}`, `PayPal hoàn tiền {code}`, `PayPal rút tiền lại (chargeback) {code}`, `Khiếu nại PayPal {mã giao dịch}`.
6. **`onlinePass`**: `OwnedDollDtos.cs` thêm `public sealed record OnlinePassDto(Guid? ProductId, string Status, DateTime ExpiresAt);` và đổi `MyDollsResponse(Guid? ActiveDollId, IReadOnlyList<OwnedDollDto> Dolls, OnlinePassDto? OnlinePass = null)`. `PaymentService.GetOnlinePassAsync(travelerId)`: gói `CreatedByAdmin == false && PaymentProviderTxnId != null && Status ∈ {Active, Expired}` có `ExpiresAt` lớn nhất; không có ⇒ null; `status = ExpiresAt > now && Status == Active ? "active" : "expired"`; `productId` = id sản phẩm slug `"nang-tam"` (không thấy ⇒ null). Controller "búp bê của tôi": `var res = await _dolls.GetMineAsync(...); return res with { OnlinePass = await _payments.GetOnlinePassAsync(...) };` — chỉ khi `res.Dolls.Count == 0` (có búp bê QR ⇒ `OnlinePass = null`, theo D5).
7. Cập nhật kiểu FE: `frontend/src/types.ts` (hoặc nơi khai báo `MyDollsResponse` phía FE — `grep -rn "activeDollId" frontend/src/types* frontend/src/lib`) thêm `onlinePass?: { productId: string | null; status: 'active' | 'expired'; expiresAt: string } | null` (chỉ kiểu, giao diện ở V4-18).

## 5. Test (`PaymentEmailTests.cs`, bản giả `IEmailService` ghi lại lời gọi)
1. SePay `paid` ⇒ 1 thư biên nhận tới email tài khoản, `language` của đơn, `premiumUntil` đúng; 1 thư Manager.
2. Gửi thư ném lỗi ⇒ đơn vẫn `paid`, API vẫn 200.
3. `unmatched` ⇒ 1 thư Manager, nội dung thư **không** chứa `content` của giao dịch.
4. Render thật mẫu biên nhận EN và VI (gọi hàm dựng body của `SmtpEmailService` nếu tách được, không thì đọc file + `Replace` như code) ⇒ không còn `{{`, có câu 11.2.
5. `onlinePass`: chưa mua ⇒ null; mua ⇒ `active`, `expiresAt` đúng; lùi `expires_at` gói ⇒ `expired`; có búp bê QR ⇒ `onlinePass` null, `dolls` như cũ.
6. `ChatQuotaService` không gọi `GetOnlinePassAsync` (đọc code — ghi trong báo cáo).

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~Payment"` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
Không (kiểm cùng V4-15/16 khi thử sandbox: xem 2 thư đến).

## 8. Commit
`feat(payments): V4-17 thư biên nhận EN/VI, thư báo Manager, búp bê bản online trong "Búp bê của tôi"`
