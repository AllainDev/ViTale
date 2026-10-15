using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Payments;

/// <summary>
/// V4-14: lõi thanh toán — điều kiện mua, tạo đơn, cấp Premium (docs/v4/10-THANH-TOAN-PREMIUM.md mục 6, 9).
/// Adapter dùng EF trực tiếp như DollOwnershipService. Gọi từ PayPal, SePay và trang Manager.
/// </summary>
public sealed class PaymentService(
    ApplicationDbContext db, IDollOwnershipService dolls, PaymentOptions options, ILogger<PaymentService> logger)
{
    private const int MaxCodeAttempts = 5;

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

    /// <summary>Tạo đơn <c>pending</c> (mục 4.1): PayPal USD +3 giờ; SePay VND +30 phút. Trùng mã ⇒ thử lại tối đa 5 lần.</summary>
    public async Task<PaymentOrder> CreateOrderAsync(Traveler t, Guid accountId, string provider, string language, DateTime utcNow, CancellationToken ct)
    {
        var paypal = provider == PaymentOrder.Providers.PayPal;
        for (var attempt = 1; ; attempt++)
        {
            var order = PaymentOrder.Create(t.Id, accountId, paypal ? PaymentOrder.Providers.PayPal : PaymentOrder.Providers.Sepay,
                paypal ? "USD" : "VND", paypal ? options.PriceUsdCents : options.PriceVnd, language,
                consentAt: utcNow, expiresAt: paypal ? utcNow.AddHours(3) : utcNow.AddMinutes(30), PaymentCode.New(), utcNow);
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
}
