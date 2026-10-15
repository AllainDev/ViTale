using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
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
    ApplicationDbContext db, IDollOwnershipService dolls, PaymentOptions options, IPayPalClient paypal, ILogger<PaymentService> logger)
{
    private const int MaxCodeAttempts = 5;

    public PaymentOptions Options => options;

    /// <summary>null = đủ điều kiện; ngược lại <c>DISABLED</c> / <c>LOGIN_REQUIRED</c> / <c>EMAIL_UNVERIFIED</c> / <c>OWNS_DOLL</c>.</summary>
    public async Task<string?> CheckEligibilityAsync(Traveler? t, CancellationToken ct)
    {
        if (!options.Enabled) return "DISABLED";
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
    public Task<bool> MarkPaidAndGrantAsync(Guid orderId, int paidAmountMinor, string providerPaymentId, string? managerNote, CancellationToken ct) =>
        // Npgsql bật retry ⇒ transaction tự mở phải chạy trong execution strategy (như UnitOfWork.ExecuteInTransactionAsync).
        db.Database.CreateExecutionStrategy().ExecuteAsync(() => MarkPaidOnceAsync(orderId, paidAmountMinor, providerPaymentId, managerNote, ct));

    private async Task<bool> MarkPaidOnceAsync(Guid orderId, int paidAmountMinor, string providerPaymentId, string? managerNote, CancellationToken ct)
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
            return false;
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
        // P4: gửi thư
        return true;
    }

    // ── PayPal (mục 7.3, 7.4) ────────────────────────────────────────────────

    private static string Usd(int cents) => (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>Đủ 4 điều kiện 7.3 bước 4: COMPLETED, USD, đúng số tiền của đơn, custom_id = id đơn.</summary>
    private static bool IsValidCapture(PaymentOrder order, string? status, string? currency, string? value, string? customId) =>
        status == "COMPLETED" && currency == "USD" && value == Usd(order.AmountMinor) && customId == order.Id.ToString();

    /// <summary>Mục 7.3: capture (gọi lặp an toàn) ⇒ trạng thái đơn sau khi xử lý.</summary>
    public async Task<string> PayPalCaptureAsync(PaymentOrder order, CancellationToken ct)
    {
        if (order.Status == PaymentOrder.Statuses.Paid || order.ProviderOrderId is null) return order.Status;
        var view = await paypal.CaptureAsync(order.ProviderOrderId, order.Id, ct);
        if (IsValidCapture(order, view.CaptureStatus, view.Currency, view.Value, view.CustomId) && view.CaptureId is not null)
            await MarkPaidAndGrantAsync(order.Id, order.AmountMinor, view.CaptureId, null, ct);
        else if (view.CaptureStatus is "DECLINED" or "FAILED")
            await TrySetStatusAsync(order.Id, PaymentOrder.Statuses.Failed, [PaymentOrder.Statuses.Pending], ct);
        else if (view.CaptureStatus == "COMPLETED")
            logger.LogWarning("PayPal capture for order {OrderId} completed but amount/custom_id mismatch — not granted", order.Id);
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
            if (order is null) return (PaymentEvent.Outcomes.Unmatched, null); // P4: thư Manager
            await PayPalCaptureAsync(order, ct);
            return (PaymentEvent.Outcomes.Processed, order.Id);
        }

        if (type is not ("PAYMENT.CAPTURE.COMPLETED" or "PAYMENT.CAPTURE.PENDING" or "PAYMENT.CAPTURE.DENIED"
            or "PAYMENT.CAPTURE.REFUNDED" or "PAYMENT.CAPTURE.REVERSED" or "CUSTOMER.DISPUTE.CREATED"))
            return (PaymentEvent.Outcomes.Ignored, null);

        if (type == "CUSTOMER.DISPUTE.CREATED")
            return (PaymentEvent.Outcomes.Processed, null); // P4: thư Manager kèm mã giao dịch; không đổi trạng thái

        var found = await FindOrderForCaptureAsync(resource, ct);
        if (found is null) return (PaymentEvent.Outcomes.Unmatched, null); // P4: thư Manager

        switch (type)
        {
            case "PAYMENT.CAPTURE.COMPLETED":
                var amount = resource.TryGetProperty("amount", out var a) ? a : default;
                var customId = Str(resource, "custom_id") ?? found.Id.ToString(); // [SANDBOX] thiếu custom_id ⇒ đã khớp qua id liên quan
                if (IsValidCapture(found, Str(resource, "status"), Str(amount, "currency_code"), Str(amount, "value"), customId)
                    && Str(resource, "id") is { } captureId)
                    await MarkPaidAndGrantAsync(found.Id, found.AmountMinor, captureId, null, ct);
                else logger.LogWarning("PayPal CAPTURE.COMPLETED for order {OrderId} mismatched — not granted", found.Id);
                break;
            case "PAYMENT.CAPTURE.DENIED":
                await TrySetStatusAsync(found.Id, PaymentOrder.Statuses.Failed, [PaymentOrder.Statuses.Pending], ct);
                break;
            case "PAYMENT.CAPTURE.REFUNDED":
                // Không tự thu hồi Premium — Manager quyết ở trang admin (P7). P4: thư Manager.
                await TrySetStatusAsync(found.Id, PaymentOrder.Statuses.Refunded, [PaymentOrder.Statuses.Paid], ct, refundedAt: now);
                break;
            case "PAYMENT.CAPTURE.REVERSED":
                if (await TrySetStatusAsync(found.Id, PaymentOrder.Statuses.Reversed, [PaymentOrder.Statuses.Paid, PaymentOrder.Statuses.Refunded], ct)
                    && found.SubscriptionId is { } subId)
                {
                    var sub = await db.PremiumSubscriptions.FirstOrDefaultAsync(s => s.Id == subId, ct);
                    if (sub is { Status: SubscriptionStatus.Active })
                    {
                        sub.Cancel(now);
                        await db.SaveChangesAsync(ct);
                    }
                }
                // P4: thư Manager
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

        var code = Str(tx, "code")?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code)) code = CodeInContent.Match((Str(tx, "content") ?? "").ToUpperInvariant()) is { Success: true } m ? m.Value : null;
        var order = code is null ? null : await db.PaymentOrders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Code == code && o.Provider == PaymentOrder.Providers.Sepay, ct);
        if (order is null) return (PaymentEvent.Outcomes.Unmatched, null); // P4: thư Manager

        if (order.Status is PaymentOrder.Statuses.Paid or PaymentOrder.Statuses.Refunded or PaymentOrder.Statuses.Reversed)
            return (PaymentEvent.Outcomes.DuplicatePayment, order.Id); // P4: thư Manager (hoàn tay)

        var paid = (int)Math.Min(amount, int.MaxValue);
        if (amount >= order.AmountMinor)
        {
            var note = amount > order.AmountMinor ? $"Thừa {amount - order.AmountMinor} đ" : null;
            // false = đơn vừa được trả bởi giao dịch khác (hoặc đã huỷ) ⇒ Manager xem tay.
            return await MarkPaidAndGrantAsync(order.Id, paid, transactionId, note, ct)
                ? (PaymentEvent.Outcomes.Processed, order.Id)
                : (PaymentEvent.Outcomes.DuplicatePayment, order.Id); // P4: thư Manager
        }

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE payment_orders SET status = 'underpaid', paid_amount_minor = {paid}
            WHERE id = {order.Id} AND status IN ('pending', 'expired')
            """, ct);
        return (PaymentEvent.Outcomes.Underpaid, order.Id); // P4: thư Manager
    }

    private static string? Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
