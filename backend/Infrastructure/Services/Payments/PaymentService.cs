using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Application.DTOs.Dolls;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Payments;

/// <summary>
/// V4-14/15/16: lõi thanh toán — điều kiện mua, tạo đơn, cấp Premium, capture + webhook PayPal, webhook SePay
/// (docs/v4/10-THANH-TOAN-PREMIUM.md mục 6, 7, 8, 9). Adapter dùng EF trực tiếp như DollOwnershipService.
/// </summary>
public sealed class PaymentService(
    ApplicationDbContext db, IDollOwnershipService dolls, PaymentOptions options, IPayPalClient paypal, IEmailService email,
    ILogger<PaymentService> logger)
{
    private const int MaxCodeAttempts = 5;

    public PaymentOptions Options => options;

    /// <summary>null = đủ điều kiện; ngược lại <c>DISABLED</c> / <c>LOGIN_REQUIRED</c> / <c>EMAIL_UNVERIFIED</c> / <c>OWNS_DOLL</c>.</summary>
    public async Task<string?> CheckEligibilityAsync(Traveler? t, CancellationToken ct)
    {
        if (!options.Enabled) return "DISABLED";
        // FINDINGS V4-014: đang thử (G1) ⇒ khách chưa đăng nhập cũng không thấy nút mua / "Đăng nhập để mua".
        if (options.TestEmails.Count > 0 && t is not { IsRegistered: true }) return "DISABLED";
        if (t is null || !t.IsRegistered || t.LinkedAccountId is not { } accountId) return "LOGIN_REQUIRED";
        var account = await db.PassportAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == accountId, ct);
        if (account is null || account.IsDeleted || account.IsLocked) return "LOGIN_REQUIRED";
        // G1 (PAYMENTS_TEST_EMAILS): đang thử trên production ⇒ chỉ các email này mua được.
        if (options.TestEmails.Count > 0 && !options.TestEmails.Contains(account.Email.Trim().ToLowerInvariant())) return "DISABLED";
        if (!account.IsEmailVerified) return "EMAIL_UNVERIFIED";
        if ((await dolls.GetMineAsync(t.Id, ct)).Dolls.Count > 0) return "OWNS_DOLL";
        return null;
    }

    /// <summary>Hạn Premium mua online xa nhất còn hiệu lực (gói không do admin tạo, có mã giao dịch); không có ⇒ null.</summary>
    public Task<DateTime?> OnlinePremiumUntilAsync(Guid travelerId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return db.PremiumSubscriptions.AsNoTracking()
            .Where(s => s.TravelerId == travelerId && !s.CreatedByAdmin && s.PaymentProviderTxnId != null
                        && s.Status == SubscriptionStatus.Active && s.ExpiresAt > now)
            .MaxAsync(s => (DateTime?)s.ExpiresAt, ct);
    }

    /// <summary>
    /// V4-17: "bản online" trong "Búp bê của tôi" — gói mua online (Active/Expired) có hạn xa nhất; không có ⇒ null.
    /// <c>ProductId</c> = sản phẩm slug "nang-tam" (búp bê duy nhất đang bán). Không gọi từ đường chat.
    /// </summary>
    public async Task<OnlinePassDto?> GetOnlinePassAsync(Guid travelerId, CancellationToken ct)
    {
        var sub = await db.PremiumSubscriptions.AsNoTracking()
            .Where(s => s.TravelerId == travelerId && !s.CreatedByAdmin && s.PaymentProviderTxnId != null
                        && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Expired))
            .OrderByDescending(s => s.ExpiresAt).FirstOrDefaultAsync(ct);
        if (sub is null) return null;
        var productId = await db.Products.AsNoTracking().Where(p => p.Slug == "nang-tam").Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
        var active = sub.Status == SubscriptionStatus.Active && sub.ExpiresAt > DateTime.UtcNow;
        return new OnlinePassDto(productId, active ? "active" : "expired", sub.ExpiresAt);
    }

    /// <summary>Tạo đơn <c>pending</c> (mục 4.1): PayPal USD +3 giờ; SePay VND +30 phút. Trùng mã ⇒ thử lại tối đa 5 lần.</summary>
    public async Task<PaymentOrder> CreateOrderAsync(Traveler t, Guid accountId, string provider, string language, DateTime utcNow, CancellationToken ct)
    {
        var isPayPal = provider == PaymentOrder.Providers.PayPal;
        for (var attempt = 1; ; attempt++)
        {
            var order = PaymentOrder.Create(t.Id, accountId, isPayPal ? PaymentOrder.Providers.PayPal : PaymentOrder.Providers.Sepay,
                isPayPal ? "USD" : "VND", isPayPal ? options.PriceUsdCents : options.PriceVnd, language,
                consentAt: utcNow, expiresAt: isPayPal ? utcNow.AddHours(3) : utcNow.AddMinutes(30), PaymentCode.New(), utcNow);
            db.PaymentOrders.Add(order);
            try
            {
                await db.SaveChangesAsync(ct);
                return order;
            }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" } && attempt < MaxCodeAttempts)
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    /// <summary>
    /// Huỷ gói Premium của đơn nếu còn Active (chargeback; Manager thu hồi khi hoàn tiền) ⇒ true nếu đã huỷ.
    /// FINDINGS V4-015: các gói cộng dồn phía sau dời sớm lại phần chưa dùng của gói bị huỷ — không thì hạn Premium không giảm.
    /// </summary>
    private async Task<bool> CancelSubscriptionAsync(Guid? subscriptionId, DateTime now, CancellationToken ct)
    {
        if (subscriptionId is not { } id) return false;
        var sub = await db.PremiumSubscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub is not { Status: SubscriptionStatus.Active } || sub.ExpiresAt <= now) return false;
        sub.Cancel(now);
        var removed = sub.ExpiresAt - (sub.StartedAt > now ? sub.StartedAt : now);
        var later = await db.PremiumSubscriptions
            .Where(s => s.TravelerId == sub.TravelerId && s.Id != sub.Id && s.Status == SubscriptionStatus.Active && s.StartedAt >= sub.ExpiresAt)
            .ToListAsync(ct);
        foreach (var s in later) s.ShiftEarlier(removed);
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// V4-20: Manager đã hoàn tiền ngoài hệ thống (PayPal / chuyển khoản lại) ⇒ đơn <c>paid</c> ⇒ <c>refunded</c>
    /// (ghi chú nối vào ghi chú cũ); tuỳ chọn thu hồi gói của đơn. Đơn đã <c>refunded</c> (webhook PayPal REFUNDED không
    /// tự thu hồi — FINDINGS V4-015) ⇒ chỉ thu hồi. false = không còn gì để làm.
    /// </summary>
    public async Task<bool> MarkRefundedAsync(PaymentOrder order, string note, bool revokePremium, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        if (order.Status == PaymentOrder.Statuses.Refunded)
        {
            if (!revokePremium || !await CancelSubscriptionAsync(order.SubscriptionId, now, ct)) return false;
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE payment_orders SET manager_note = LEFT(CONCAT_WS(' | ', manager_note, {note}), 500) WHERE id = {order.Id}
                """, ct);
            return true;
        }
        var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE payment_orders SET status = 'refunded', refunded_at = {now}, manager_note = LEFT(CONCAT_WS(' | ', manager_note, {note}), 500)
            WHERE id = {order.Id} AND status = 'paid'
            """, ct);
        if (updated == 0) return false;
        if (revokePremium) await CancelSubscriptionAsync(order.SubscriptionId, now, ct);
        return true;
    }

    /// <summary>V4-20 (mục 11.1): số tiền hoàn đề xuất = phần ngày chưa dùng, làm tròn xuống tới cent (USD) / 1.000 đ (VND).</summary>
    public static (int DaysUsed, int AmountMinor, bool Within14Days) RefundQuote(int amountMinor, string currency, DateTime paidAtUtc, DateTime nowUtc, int days)
    {
        var elapsed = nowUtc - paidAtUtc;
        var daysUsed = Math.Max(0, (int)Math.Ceiling(elapsed.TotalDays));
        var raw = (long)amountMinor * Math.Max(0, days - daysUsed) / days;
        var step = currency == "VND" ? 1000 : 1;
        return (daysUsed, (int)(raw / step * step), elapsed <= TimeSpan.FromDays(14));
    }

    /// <summary>Đổi trạng thái đơn chỉ khi đang ở 1 trong <paramref name="from"/> (mục 4.3) ⇒ true nếu đổi được.</summary>
    public async Task<bool> TrySetStatusAsync(Guid orderId, string to, string[] from, CancellationToken ct, DateTime? refundedAt = null) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE payment_orders SET status = {to}, refunded_at = COALESCE({refundedAt}, refunded_at)
            WHERE id = {orderId} AND status = ANY({from})
            """, ct) > 0;

    /// <summary>
    /// Mục 9: trong 1 transaction — đổi đơn sang <c>paid</c> chỉ khi đang pending/expired/underpaid (0 dòng ⇒ đã xử lý ⇒ false),
    /// cấp gói cộng dồn từ max(now, hạn gói Active xa nhất), ghi subscription_id. Gọi lặp / song song an toàn.
    /// </summary>
    public async Task<bool> MarkPaidAndGrantAsync(Guid orderId, int paidAmountMinor, string providerPaymentId, string? managerNote, CancellationToken ct)
    {
        // Npgsql bật retry ⇒ transaction tự mở phải chạy trong execution strategy (như UnitOfWork.ExecuteInTransactionAsync).
        var sub = await db.Database.CreateExecutionStrategy()
            .ExecuteAsync(() => MarkPaidOnceAsync(orderId, paidAmountMinor, providerPaymentId, managerNote, ct));
        if (sub is null) return false;
        await SendPaidEmailsAsync(orderId, sub.ExpiresAt, ct); // mục 9 bước 4: sau commit
        return true;
    }

    private async Task<PremiumSubscription?> MarkPaidOnceAsync(Guid orderId, int paidAmountMinor, string providerPaymentId, string? managerNote, CancellationToken ct)
    {
        db.ChangeTracker.Clear(); // lần thử lại không mang theo gói đã Add ở lần trước
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Dòng bị khoá tới hết transaction ⇒ lời gọi song song chờ rồi thấy 'paid' ⇒ 0 dòng.
        var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE payment_orders
            SET status = 'paid', paid_at = {now}, paid_amount_minor = {paidAmountMinor}, provider_payment_id = {providerPaymentId},
                manager_note = COALESCE({managerNote}, manager_note)
            WHERE id = {orderId} AND status IN ('pending', 'expired', 'underpaid')
            """, ct);
        if (updated == 0)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        var travelerId = await db.PaymentOrders.Where(o => o.Id == orderId).Select(o => o.TravelerId).SingleAsync(ct);
        // ponytail: 2 đơn KHÁC NHAU của cùng 1 người trả cùng lúc có thể tính cùng mốc start (mất tối đa 30 ngày cộng dồn) — Manager bù tay.
        var latest = await db.PremiumSubscriptions
            .Where(s => s.TravelerId == travelerId && s.Status == SubscriptionStatus.Active && s.ExpiresAt > now)
            .MaxAsync(s => (DateTime?)s.ExpiresAt, ct);
        var sub = PremiumSubscription.CreatePaid(travelerId, latest is { } l && l > now ? l : now, options.Days, providerPaymentId, now);
        db.PremiumSubscriptions.Add(sub);
        await db.SaveChangesAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE payment_orders SET subscription_id = {sub.Id} WHERE id = {orderId}", ct);
        await tx.CommitAsync(ct);
        logger.LogInformation("Payment order {OrderId} paid, premium until {ExpiresAt:o}", orderId, sub.ExpiresAt);
        return sub;
    }

    // ── Thư (mục 10, V4-17): không chèn chữ do khách tự nhập; lỗi gửi chỉ log, không làm hỏng đơn ──

    private static string Money(int minor, string currency) => currency == "USD"
        ? $"{Usd(minor)} USD"
        : $"{minor.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.')} đ";

    private static string Gateway(string provider, bool vi) => provider == PaymentOrder.Providers.PayPal ? "PayPal"
        : vi ? "Chuyển khoản MB Bank" : "Bank transfer (MB Bank)";

    private async Task SendPaidEmailsAsync(Guid orderId, DateTime premiumUntil, CancellationToken ct)
    {
        string? code = null;
        try
        {
            var o = await db.PaymentOrders.AsNoTracking().SingleAsync(x => x.Id == orderId, ct);
            code = o.Code;
            var to = await db.PassportAccounts.Where(a => a.Id == o.AccountId).Select(a => a.Email).SingleAsync(ct);
            var amount = Money(o.PaidAmountMinor ?? o.AmountMinor, o.Currency);
            var paidAt = o.PaidAt ?? DateTime.UtcNow;
            await email.SendPaymentReceiptAsync(to, o.Language, o.Code, amount, Gateway(o.Provider, o.Language == "vi"), paidAt, premiumUntil, ct);
            List<string> lines = [$"Cổng: {Gateway(o.Provider, vi: true)}", $"Số tiền: {amount}", $"Email khách: {to}",
                 $"Premium đến: {SmtpEmailService.VnTime(premiumUntil)}"];
            if (o.PaidAmountMinor > o.AmountMinor) lines.Add($"Chuyển thừa {Money(o.PaidAmountMinor.Value - o.AmountMinor, o.Currency)} — cần hoàn phần thừa");
            await email.SendPaymentManagerNotifyAsync($"Đơn {o.Code} đã thanh toán", lines, AdminPath(o.Code), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Payment emails for order {Code} failed — order stays paid", code);
        }
    }

    private static string AdminPath(string? code) =>
        code is null ? "/admin/payments?tab=unmatched" : $"/admin/payments?code={Uri.EscapeDataString(code)}";

    /// <summary>Thư Manager cho ca cần xử lý tay; <paramref name="code"/> null ⇒ link tab "chưa khớp".</summary>
    private async Task NotifyManagerAsync(string title, IReadOnlyList<string> lines, string? code, CancellationToken ct)
    {
        try { await email.SendPaymentManagerNotifyAsync(title, lines, AdminPath(code), ct); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Payment manager email '{Title}' failed", title);
        }
    }

    private const string SeeAdmin = "Xem chi tiết ở trang Thanh toán";

    // ── PayPal (mục 7.3, 7.4) ────────────────────────────────────────────────

    private static string Usd(int cents) => (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>Đủ 4 điều kiện 7.3 bước 4: COMPLETED, USD, đúng số tiền của đơn, custom_id = id đơn.</summary>
    private static bool IsValidCapture(PaymentOrder order, string? status, string? currency, string? value, string? customId) =>
        status == "COMPLETED" && currency == "USD" && value == Usd(order.AmountMinor) && customId == order.Id.ToString();

    private async Task CaptureMismatchAsync(PaymentOrder order, CancellationToken ct)
    {
        logger.LogWarning("PayPal capture for order {OrderId} completed but amount/custom_id mismatch — not granted", order.Id);
        await NotifyManagerAsync($"PayPal đã thu tiền nhưng không khớp đơn {order.Code}",
            ["Cổng: PayPal", "Số tiền / mã đơn ở PayPal khác đơn — chưa cấp Premium", "Kiểm ở PayPal rồi kích hoạt tay hoặc hoàn tiền"], order.Code, ct);
    }

    /// <summary>Mục 7.3: capture (gọi lặp an toàn) ⇒ trạng thái đơn sau khi xử lý.</summary>
    public async Task<string> PayPalCaptureAsync(PaymentOrder order, CancellationToken ct)
    {
        // Đơn đã huỷ / lỗi (khách huỷ ở PayPal rồi quay lại duyệt) ⇒ KHÔNG thu tiền — khách tạo đơn mới (mục 4.3: cancelled là cuối).
        if (order.Status is not (PaymentOrder.Statuses.Pending or PaymentOrder.Statuses.Expired) || order.ProviderOrderId is null)
            return order.Status;
        var view = await paypal.CaptureAsync(order.ProviderOrderId, order.Id, ct);
        if (IsValidCapture(order, view.CaptureStatus, view.Currency, view.Value, view.CustomId) && view.CaptureId is not null)
            await MarkPaidAndGrantAsync(order.Id, order.AmountMinor, view.CaptureId, null, ct);
        else if (view.CaptureStatus is "DECLINED" or "FAILED")
            await TrySetStatusAsync(order.Id, PaymentOrder.Statuses.Failed, [PaymentOrder.Statuses.Pending], ct);
        else if (view.CaptureStatus == "COMPLETED")
            await CaptureMismatchAsync(order, ct);
        // PENDING / order chưa duyệt (PAYER_ACTION_REQUIRED, CREATED) ⇒ giữ nguyên, chờ webhook.
        return await db.PaymentOrders.AsNoTracking().Where(o => o.Id == order.Id).Select(o => o.Status).SingleAsync(ct);
    }

    /// <summary>
    /// Ghi sự kiện (unique provider + id). Đã có và đã xử lý xong (outcome khác null) ⇒ <c>AlreadyDone</c>;
    /// đã có mà outcome null (lần trước lỗi giữa chừng) ⇒ trả lại để xử lý lại.
    /// </summary>
    public async Task<(PaymentEvent Event, bool AlreadyDone)> RecordEventAsync(string provider, string providerEventId, string eventType,
        string payloadJson, CancellationToken ct, int? amountMinor = null, string? currency = null)
    {
        var ev = PaymentEvent.Create(provider, providerEventId, eventType, payloadJson, DateTime.UtcNow, amountMinor: amountMinor, currency: currency);
        db.PaymentEvents.Add(ev);
        try
        {
            await db.SaveChangesAsync(ct);
            return (ev, false);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        {
            db.ChangeTracker.Clear();
            var existing = await db.PaymentEvents.SingleAsync(e => e.Provider == provider && e.ProviderEventId == providerEventId, ct);
            return (existing, existing.Outcome is not null);
        }
    }

    public async Task SetEventOutcomeAsync(Guid eventId, string outcome, Guid? orderId, CancellationToken ct) =>
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE payment_events SET outcome = {outcome}, order_id = COALESCE({orderId}, order_id) WHERE id = {eventId}", ct);

    /// <summary>Mục 7.4 bước 4 ⇒ (outcome, đơn liên quan).</summary>
    public async Task<(string Outcome, Guid? OrderId)> HandlePayPalEventAsync(JsonElement evt, CancellationToken ct)
    {
        var type = Str(evt, "event_type");
        var resource = evt.TryGetProperty("resource", out var r) ? r : default;
        var now = DateTime.UtcNow;

        if (type == "CHECKOUT.ORDER.APPROVED")
        {
            var providerOrderId = Str(resource, "id");
            var order = providerOrderId is null ? null
                : await db.PaymentOrders.AsNoTracking().FirstOrDefaultAsync(o => o.ProviderOrderId == providerOrderId, ct);
            if (order is null)
            {
                await NotifyManagerAsync("Giao dịch chưa khớp", ["Cổng: PayPal", SeeAdmin], null, ct);
                return (PaymentEvent.Outcomes.Unmatched, null);
            }
            await PayPalCaptureAsync(order, ct);
            return (PaymentEvent.Outcomes.Processed, order.Id);
        }

        if (type is not ("PAYMENT.CAPTURE.COMPLETED" or "PAYMENT.CAPTURE.PENDING" or "PAYMENT.CAPTURE.DENIED"
            or "PAYMENT.CAPTURE.REFUNDED" or "PAYMENT.CAPTURE.REVERSED" or "CUSTOMER.DISPUTE.CREATED"))
            return (PaymentEvent.Outcomes.Ignored, null);

        if (type == "CUSTOMER.DISPUTE.CREATED")
        {
            // Không đổi trạng thái — chỉ báo Manager kèm mã giao dịch. [SANDBOX] vị trí disputed_transactions[0].seller_transaction_id
            var txnId = resource.ValueKind == JsonValueKind.Object && resource.TryGetProperty("disputed_transactions", out var dts)
                        && dts.ValueKind == JsonValueKind.Array && dts.GetArrayLength() > 0 ? Str(dts[0], "seller_transaction_id") : null;
            var disputed = txnId is null ? null
                : await db.PaymentOrders.AsNoTracking().FirstOrDefaultAsync(o => o.ProviderPaymentId == txnId, ct);
            await NotifyManagerAsync($"Khiếu nại PayPal {txnId ?? Str(resource, "dispute_id") ?? "(không rõ mã)"}",
                ["Cổng: PayPal", disputed is null ? "Chưa khớp được đơn — " + SeeAdmin : $"Đơn: {disputed.Code}"], disputed?.Code, ct);
            return (PaymentEvent.Outcomes.Processed, disputed?.Id);
        }

        var found = await FindOrderForCaptureAsync(resource, ct);
        if (found is null)
        {
            await NotifyManagerAsync("Giao dịch chưa khớp", ["Cổng: PayPal", SeeAdmin], null, ct);
            return (PaymentEvent.Outcomes.Unmatched, null);
        }

        switch (type)
        {
            case "PAYMENT.CAPTURE.COMPLETED":
                var amount = resource.TryGetProperty("amount", out var a) ? a : default;
                var customId = Str(resource, "custom_id") ?? found.Id.ToString(); // [SANDBOX] thiếu custom_id ⇒ đã khớp qua id liên quan
                if (IsValidCapture(found, Str(resource, "status"), Str(amount, "currency_code"), Str(amount, "value"), customId)
                    && Str(resource, "id") is { } captureId)
                {
                    if (!await MarkPaidAndGrantAsync(found.Id, found.AmountMinor, captureId, null, ct)
                        && await db.PaymentOrders.AsNoTracking().Where(o => o.Id == found.Id).Select(o => o.Status).SingleAsync(ct)
                            is PaymentOrder.Statuses.Cancelled or PaymentOrder.Statuses.Failed)
                        await NotifyManagerAsync($"PayPal đã thu tiền cho đơn đã huỷ {found.Code}",
                            ["Cổng: PayPal", $"Số tiền: {Money(found.AmountMinor, found.Currency)}", "Chưa cấp Premium — kích hoạt tay hoặc hoàn tiền"],
                            found.Code, ct);
                }
                else await CaptureMismatchAsync(found, ct);
                break;
            case "PAYMENT.CAPTURE.DENIED":
                await TrySetStatusAsync(found.Id, PaymentOrder.Statuses.Failed, [PaymentOrder.Statuses.Pending], ct);
                break;
            case "PAYMENT.CAPTURE.REFUNDED":
                // Không tự thu hồi Premium — Manager quyết ở trang admin (P7).
                await TrySetStatusAsync(found.Id, PaymentOrder.Statuses.Refunded, [PaymentOrder.Statuses.Paid], ct, refundedAt: now);
                await NotifyManagerAsync($"PayPal hoàn tiền {found.Code}",
                    ["Cổng: PayPal", $"Số tiền đơn: {Money(found.AmountMinor, found.Currency)}", "Premium chưa bị thu hồi — quyết ở trang Thanh toán"],
                    found.Code, ct);
                break;
            case "PAYMENT.CAPTURE.REVERSED":
                if (await TrySetStatusAsync(found.Id, PaymentOrder.Statuses.Reversed, [PaymentOrder.Statuses.Paid, PaymentOrder.Statuses.Refunded], ct))
                    await CancelSubscriptionAsync(found.SubscriptionId, now, ct);
                await NotifyManagerAsync($"PayPal rút tiền lại (chargeback) {found.Code}",
                    ["Cổng: PayPal", $"Số tiền đơn: {Money(found.AmountMinor, found.Currency)}", "Gói Premium của đơn đã bị huỷ"], found.Code, ct);
                break;
        }
        return (PaymentEvent.Outcomes.Processed, found.Id);
    }

    /// <summary>
    /// Tìm đơn cho sự kiện capture/refund: <c>custom_id</c> = id đơn; id capture = provider_payment_id;
    /// link <c>rel=up</c> trỏ tới capture (refund); <c>supplementary_data.related_ids.order_id</c> — [SANDBOX] các vị trí cần kiểm thật.
    /// </summary>
    private async Task<PaymentOrder?> FindOrderForCaptureAsync(JsonElement resource, CancellationToken ct)
    {
        if (Guid.TryParse(Str(resource, "custom_id"), out var orderId)
            && await db.PaymentOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, ct) is { } byCustom)
            return byCustom;

        var captureIds = new List<string>();
        if (Str(resource, "id") is { } id) captureIds.Add(id);
        if (resource.ValueKind == JsonValueKind.Object && resource.TryGetProperty("links", out var links) && links.ValueKind == JsonValueKind.Array)
            foreach (var l in links.EnumerateArray())
                if (Str(l, "rel") == "up" && Str(l, "href") is { } href && href.Contains("/captures/"))
                    captureIds.Add(href[(href.LastIndexOf('/') + 1)..]);
        if (captureIds.Count > 0
            && await db.PaymentOrders.AsNoTracking().FirstOrDefaultAsync(o => o.ProviderPaymentId != null && captureIds.Contains(o.ProviderPaymentId), ct) is { } byCapture)
            return byCapture;

        var related = resource.ValueKind == JsonValueKind.Object && resource.TryGetProperty("supplementary_data", out var sd)
                      && sd.TryGetProperty("related_ids", out var ri) ? Str(ri, "order_id") : null;
        return related is null ? null
            : await db.PaymentOrders.AsNoTracking().FirstOrDefaultAsync(o => o.ProviderOrderId == related, ct);
    }

    // ── SePay (mục 8.3) ──────────────────────────────────────────────────────

    private static readonly Regex CodeInContent = new("VTL[23456789A-HJKMNP-Z]{8}", RegexOptions.Compiled);

    /// <summary>
    /// Mục 8.3 bước 5–8 (chữ ký đã kiểm ở controller). Ghi event trước (unique sepay + id; đã xử lý ⇒ thoát), rồi khớp mã + số tiền.
    /// Lỗi bất ngờ ⇒ nổi lên ⇒ 500 ⇒ SePay gửi lại; outcome còn null ⇒ lần sau xử lý lại.
    /// </summary>
    public async Task HandleSepayAsync(JsonElement tx, string rawJson, string transactionId, CancellationToken ct)
    {
        var type = Str(tx, "transferType");
        var amount = tx.TryGetProperty("transferAmount", out var a) && a.TryGetInt64(out var x) ? x : 0;
        var (ev, done) = await RecordEventAsync(PaymentOrder.Providers.Sepay, transactionId, type == "in" ? "transfer_in" : "transfer_out",
            rawJson, ct, (int)Math.Clamp(amount, int.MinValue, int.MaxValue), "VND");
        if (done) return;

        var (outcome, orderId) = await MatchSepayAsync(tx, type, amount, transactionId, ct);
        await SetEventOutcomeAsync(ev.Id, outcome, orderId, ct);
    }

    private async Task<(string Outcome, Guid? OrderId)> MatchSepayAsync(JsonElement tx, string? type, long amount, string transactionId, CancellationToken ct)
    {
        if (type != "in" || Str(tx, "accountNumber") != options.VietQrAccountNo) return (PaymentEvent.Outcomes.Ignored, null);

        // Trường `code` SePay tự tách (có thể lệch) + mọi mã VTL… trong nội dung chuyển khoản.
        var codes = CodeInContent.Matches((Str(tx, "content") ?? "").ToUpperInvariant()).Select(m => m.Value).ToList();
        if (Str(tx, "code")?.Trim().ToUpperInvariant() is { Length: > 0 } sepayCode) codes.Insert(0, sepayCode);
        var order = codes.Count == 0 ? null : (await db.PaymentOrders.AsNoTracking()
                .Where(o => codes.Contains(o.Code) && o.Provider == PaymentOrder.Providers.Sepay).ToListAsync(ct))
            .OrderBy(o => codes.IndexOf(o.Code)).FirstOrDefault();
        // Thư "chưa khớp" không ghi số tiền / nội dung CK (khách tự nhập) — Manager xem ở trang Thanh toán.
        if (order is null)
        {
            await NotifyManagerAsync("Giao dịch chưa khớp", [$"Cổng: {Gateway(PaymentOrder.Providers.Sepay, vi: true)}", SeeAdmin], null, ct);
            return (PaymentEvent.Outcomes.Unmatched, null);
        }

        var paid = (int)Math.Min(amount, int.MaxValue);
        var done = order.Status is PaymentOrder.Statuses.Paid or PaymentOrder.Statuses.Refunded or PaymentOrder.Statuses.Reversed;
        if (!done && amount < order.AmountMinor)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE payment_orders SET status = 'underpaid', paid_amount_minor = {paid}
                WHERE id = {order.Id} AND status IN ('pending', 'expired')
                """, ct);
            await NotifyManagerAsync($"Thiếu tiền {order.Code}",
                [$"Cổng: {Gateway(order.Provider, vi: true)}", $"Cần: {Money(order.AmountMinor, "VND")}", $"Đã nhận: {Money(paid, "VND")}"], order.Code, ct);
            return (PaymentEvent.Outcomes.Underpaid, order.Id);
        }
        if (!done)
        {
            var note = amount > order.AmountMinor ? $"Thừa {amount - order.AmountMinor} đ" : null;
            if (await MarkPaidAndGrantAsync(order.Id, paid, transactionId, note, ct)) return (PaymentEvent.Outcomes.Processed, order.Id);
            order = await db.PaymentOrders.AsNoTracking().SingleAsync(o => o.Id == order.Id, ct); // vừa đổi trạng thái song song / đã huỷ
        }
        // Chính giao dịch này đã cấp (lần trước lỗi sau khi cấp, trước khi ghi outcome) ⇒ không phải chuyển trùng.
        if (order.ProviderPaymentId == transactionId) return (PaymentEvent.Outcomes.Processed, order.Id);

        await NotifyManagerAsync($"Chuyển trùng {order.Code}",
            [$"Cổng: {Gateway(order.Provider, vi: true)}", $"Số tiền giao dịch: {Money(paid, "VND")}", $"Trạng thái đơn: {order.Status} — cần hoàn tay"],
            order.Code, ct);
        return (PaymentEvent.Outcomes.DuplicatePayment, order.Id);
    }

    private static string? Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
