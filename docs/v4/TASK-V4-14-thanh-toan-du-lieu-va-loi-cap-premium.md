# TASK-V4-14 — Thanh toán P1: bảng dữ liệu, cấu hình, điều kiện mua, lõi cấp Premium

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-00 … V4-13 xong (đặc biệt V4-09 proxy, V4-13 đổi chữ ký `IEmailService`); P0 (tài khoản PayPal/SePay) có thể chưa xong |
| Effort | M (1 migration) |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P1 |
| Skill | `backend-patterns`, `postgres-patterns`, `csharp-testing`, `security-review` |

**Đặc tả gốc**: `docs/v4/10-THANH-TOAN-PREMIUM.md` mục 1 (D1–D5), 4, 5, 6 (đoạn "Điều kiện đủ điều kiện mua"), 9. Task này **không** tự đổi tên cột, trạng thái, biến môi trường, giá, số ngày ở đó. Chỗ khác code thật ⇒ DỪNG, ghi FINDINGS, hỏi.

## 1. Mục tiêu (kiểm được)
1. Có 2 bảng `payment_orders`, `payment_events` đúng mục 4 (cột, kiểu, unique, index, FK `Restrict`).
2. `PaymentOptions` đọc đủ biến mục 5 (một lần lúc khởi động); thiếu biến PayPal/SePay **không** làm app lỗi khởi động khi `PAYMENTS_ENABLED=false`.
3. `PaymentService.CheckEligibilityAsync(traveler)` trả `null` (đủ điều kiện) hoặc lý do `LOGIN_REQUIRED` / `EMAIL_UNVERIFIED` / `OWNS_DOLL` / `DISABLED`.
4. `PaymentService.MarkPaidAndGrantAsync(...)` đúng mục 9: gọi 2 lần song song cùng đơn ⇒ **1** gói; mua khi còn 10 ngày ⇒ hạn mới = hạn cũ + 30 ngày.
5. Chưa có endpoint nào (P2, P3 làm).

## 2. Hiện trạng (đã xác minh 15/10)
- `backend/Domain/Entities/PremiumSubscription.cs`: `CreateMonthly(travelerId, utcNow, txnId, createdByAdmin)` (Status `Pending`, `ExpiresAt = utcNow + 30`), `Activate(utcNow, txnId)` **đặt lại `StartedAt = utcNow`** ⇒ không dùng được cho gói cộng dồn (StartedAt tương lai). `Cancel` (Active ⇒ Cancelled), `Expire`, `IsCurrentlyActive`.
- `ChatQuotaService.IsPremiumAsync` = `GetActiveByTravelerAsync(traveler, now) is not null || (await _dolls.GetMineAsync(traveler)).Dolls.Count > 0`.
- `PassportAccount`: `IsEmailVerified`, `IsLocked`, `IsDeleted` (`DeletedAt`). `Traveler.IsRegistered`, `LinkedAccountId`.
- `DollOwnershipService.GetMineAsync(travelerId)` ⇒ `MyDollsResponse(ActiveDollId, Dolls)` (búp bê QR, vĩnh viễn) — nguồn duy nhất để biết "có búp bê".
- Mẫu adapter dùng EF trực tiếp: `backend/Infrastructure/Services/DollOwnershipService.cs`. Quy ước cột: `HasColumnName("snake_case")` trong `ApplicationDbContext.OnModelCreating`; Id `Guid.CreateVersion7()`.
- Test DB thật: `backend/Application.Tests/Fixtures/PostgresFixture.cs`; integration: `ViTaleApiFactory` + `_factory.WithDbAsync`.

## 3. Phạm vi file
TẠO `backend/Domain/Entities/PaymentOrder.cs`, `PaymentEvent.cs`; `PremiumSubscription.cs` (thêm `CreatePaid`); `ApplicationDbContext.cs`; migration `AddPayments`; TẠO `backend/Infrastructure/Services/Payments/PaymentOptions.cs`, `PaymentService.cs`, `PaymentCode.cs`; `Program.cs` (đăng ký DI + bind options); `.env.example` (khối biến mục 5, giá trị rỗng/mặc định, `PAYMENTS_ENABLED=false`); TẠO `backend/WebApi.IntegrationTests/PaymentCoreTests.cs`; `docs/v4/PROGRESS.md`.

## 4. Các bước
1. **Entity** `PaymentOrder` (các trường mục 4.1, setter `private`, factory `Create(travelerId, accountId, provider, currency, amountMinor, language, consentAt, expiresAt, code, utcNow)`), `PaymentEvent` (mục 4.2). Trạng thái lưu dạng **chuỗi** đúng chữ thường ở 4.3 (`"pending"`, `"paid"`…) — khai báo hằng trong `PaymentOrder.Statuses`; `provider` `"paypal"`/`"sepay"`; `outcome` hằng trong `PaymentEvent.Outcomes`, cột **cho phép null** (null = đã nhận, đang/chưa xử lý xong — V4-15/16 dựa vào đây để xử lý lại khi nhà cung cấp gửi lại sau lỗi).
2. **DbContext**: tên bảng/cột snake_case đúng mục 4; `code` unique; `provider_order_id`, `provider_payment_id` unique (cho phép null — Postgres unique bỏ qua null); `(provider, provider_event_id)` unique; index `(traveler_id, created_at desc)`, `(status, created_at desc)`; FK `Restrict`; `payload` `jsonb` (kiểu `string` + `HasColumnType("jsonb")`).
3. **Migration**: `dotnet ef migrations add AddPayments --project Infrastructure --startup-project WebApi`. Mở file migration kiểm: chỉ tạo 2 bảng + index/FK, không đụng bảng khác.
4. **`PaymentCode.New()`**: `"VTL"` + 8 ký tự ngẫu nhiên (`RandomNumberGenerator.GetInt32`) từ `"23456789ABCDEFGHJKMNPQRSTUVWXYZ"`. Tạo đơn: trùng `code` (unique) ⇒ thử lại tối đa 5 lần (mẫu `RequestsController` bắt `PostgresException 23505`).
5. **`PremiumSubscription.CreatePaid(Guid travelerId, DateTime startUtc, int days, string txnId, DateTime utcNow)`**: `Status = Active` ngay (không qua `Activate`), `Plan = Monthly`, `StartedAt = startUtc`, `ExpiresAt = startUtc.AddDays(days)`, `PaymentProviderTxnId = txnId`, `CreatedByAdmin = false`, `CreatedAt = utcNow`. Không sửa `CreateMonthly`/`Activate`.
6. **`PaymentOptions`** (record, bind từ `IConfiguration` 1 lần, đăng ký singleton): `Enabled` (`PAYMENTS_ENABLED == "true"`), `Days` (mặc định 30), `PriceUsdCents` (499), `PriceVnd` (100000), `PayPalEnv` (`sandbox`), `PayPalBaseUrl` (suy ra mục 5), `PayPalClientId`, `PayPalClientSecret`, `PayPalWebhookId`, `SepayWebhookSecret`, `VietQrBank` (`MBBank`), `VietQrAccountNo`, `VietQrAccountName`, `NotifyEmail` (mặc định = `REQUESTS_NOTIFY_EMAIL`), `FrontendUrl` (từ `FrontendUrl`, bỏ `/` cuối), `TestEmails` (từ `PAYMENTS_TEST_EMAILS`, tách dấu phẩy, `Trim().ToLowerInvariant()`, bỏ rỗng). **[Đề xuất 15/10 — chờ chủ dự án duyệt, xem `00-DECISIONS.md` G1]**: `TestEmails` khác rỗng ⇒ chỉ các email này mua được (để thử PayPal sandbox / SePay trên production mà khách thật không thấy nút mua). `Enabled = true` mà thiếu biến bí mật bắt buộc ⇒ log **Error** 1 lần lúc khởi động và coi như `Enabled = false` (không ném lỗi).
7. **`PaymentService`** (scoped, `ApplicationDbContext`, `IDollOwnershipService`, `PaymentOptions`, `IEmailService`, `ILogger`):
   - `Task<string?> CheckEligibilityAsync(Traveler? t, CancellationToken)`: `!Enabled` ⇒ `"DISABLED"`; `t is null || !t.IsRegistered` ⇒ `"LOGIN_REQUIRED"`; tài khoản (`LinkedAccountId`) không có / `IsDeleted` / `IsLocked` ⇒ `"LOGIN_REQUIRED"`; `TestEmails` khác rỗng và email tài khoản (chữ thường) không có trong danh sách ⇒ `"DISABLED"`; `!IsEmailVerified` ⇒ `"EMAIL_UNVERIFIED"`; `GetMineAsync(t.Id).Dolls.Count > 0` ⇒ `"OWNS_DOLL"`; còn lại `null`.
   - `Task<PaymentOrder> CreateOrderAsync(Traveler t, Guid accountId, string provider, string language, DateTime utcNow, CancellationToken)`: tiền + hạn theo mục 4.1 (`paypal`: USD, `PriceUsdCents`, +3 giờ; `sepay`: VND, `PriceVnd`, +30 phút), `consent_at = utcNow`.
   - `Task<bool> MarkPaidAndGrantAsync(Guid orderId, int paidAmountMinor, string providerPaymentId, string? managerNote, CancellationToken)` đúng mục 9 bước 1–3 trong **1 transaction** (`db.Database.BeginTransactionAsync`); bước 1 bằng `ExecuteSqlInterpolatedAsync` có điều kiện trạng thái, 0 dòng ⇒ rollback, trả `false`. Bước 2: `start = max(utcNow, max ExpiresAt của gói Status=Active && ExpiresAt > utcNow của traveler)` ⇒ `CreatePaid`. Bước 3: cập nhật `subscription_id`. Commit ⇒ trả `true`. **Thư** (mục 10) để P4 thêm — ở đây để chỗ `// P4: gửi thư` (không gửi gì).
   - Cách chặn cấp trùng khi 2 lời gọi song song: chính câu `UPDATE … WHERE status IN (...)` (dòng bị khoá tới hết transaction thứ nhất; transaction thứ hai thấy `paid` ⇒ 0 dòng).
8. `.env.example`: thêm khối biến mục 5 kèm chú thích "bí mật — đặt bằng Secret Manager, không commit".

## 5. Test (`PaymentCoreTests.cs`, `[Collection("api")]`, lấy `PaymentService` từ scope của `_factory.Services`; bật `PAYMENTS_ENABLED=true` + biến giả qua `WithWebHostBuilder(b => b.UseSetting(...))`)
1. `PaymentCode.New()` 1.000 lần: đúng regex `^VTL[23456789A-HJKMNP-Z]{8}$`.
2. Điều kiện: khách ẩn danh ⇒ `LOGIN_REQUIRED`; tài khoản chưa xác minh ⇒ `EMAIL_UNVERIFIED`; có búp bê (mẫu `DollClaimTests`) ⇒ `OWNS_DOLL`; đủ ⇒ `null`; `PAYMENTS_ENABLED=false` ⇒ `DISABLED`.
3. Đơn `paypal` ⇒ `USD`, 499, hết hạn +3 giờ; `sepay` ⇒ `VND`, 100000, +30 phút.
4. 2 `MarkPaidAndGrantAsync` song song (2 scope riêng, `Task.WhenAll`) ⇒ đúng 1 trả `true`, đúng 1 dòng `premium_subscriptions` mới, đơn `paid`.
5. Cộng dồn: đã có gói Active hết hạn sau 10 ngày ⇒ gói mới `StartedAt` = hạn cũ, `ExpiresAt` = hạn cũ + 30 ngày; `GET /api/v1/chat/quota` (đăng nhập tài khoản đó) ⇒ `mode = "premium"`.
6. Đơn `cancelled` ⇒ `MarkPaidAndGrantAsync` trả `false`, không tạo gói.
7. `PAYMENTS_TEST_EMAILS="a@x.com"` ⇒ tài khoản `A@x.com` đủ điều kiện, tài khoản khác ⇒ `DISABLED`.
8. Thiếu `PAYPAL_CLIENT_ID` khi `PAYMENTS_ENABLED=true` ⇒ app vẫn khởi động, `CheckEligibilityAsync` ⇒ `DISABLED`.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~PaymentCore"` | PASS |
| `dotnet test backend/backend.slnx` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
Không (migration chạy trên production ở V4-22).

## 8. Commit
`feat(payments): V4-14 bảng đơn thanh toán, điều kiện mua, cấp Premium cộng dồn 30 ngày`
