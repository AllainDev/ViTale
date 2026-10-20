using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// A traveler's premium subscription. One row per purchase attempt.
/// Active subscription with ExpiresAt > now grants 50/day chat quota.
/// </summary>
public class PremiumSubscription
{
    public Guid Id { get; private set; }
    public Guid TravelerId { get; private set; }
    public SubscriptionPlan Plan { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? PaymentProviderTxnId { get; private set; }
    public bool CreatedByAdmin { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // EF constructor
    private PremiumSubscription() { }

    public static PremiumSubscription CreateMonthly(
        Guid travelerId, DateTime utcNow, string? paymentTxnId, bool createdByAdmin)
    {
        return new PremiumSubscription
        {
            Id = Guid.CreateVersion7(),
            TravelerId = travelerId,
            Plan = SubscriptionPlan.Monthly,
            Status = SubscriptionStatus.Pending,
            StartedAt = utcNow,
            ExpiresAt = utcNow.AddDays(30),
            PaymentProviderTxnId = paymentTxnId,
            CreatedByAdmin = createdByAdmin,
            CreatedAt = utcNow,
        };
    }

    public static PremiumSubscription CreateYearly(
        Guid travelerId, DateTime utcNow, string? paymentTxnId, bool createdByAdmin)
    {
        return new PremiumSubscription
        {
            Id = Guid.CreateVersion7(),
            TravelerId = travelerId,
            Plan = SubscriptionPlan.Yearly,
            Status = SubscriptionStatus.Pending,
            StartedAt = utcNow,
            ExpiresAt = utcNow.AddDays(365),
            PaymentProviderTxnId = paymentTxnId,
            CreatedByAdmin = createdByAdmin,
            CreatedAt = utcNow,
        };
    }

    /// <summary>
    /// V4-14: gói mua online, Active ngay (không qua <see cref="Activate"/> — hàm đó đặt lại StartedAt = now).
    /// <paramref name="startUtc"/> có thể ở tương lai (cộng dồn sau gói đang còn hạn).
    /// </summary>
    public static PremiumSubscription CreatePaid(Guid travelerId, DateTime startUtc, int days, string txnId, DateTime utcNow)
    {
        return new PremiumSubscription
        {
            Id = Guid.CreateVersion7(),
            TravelerId = travelerId,
            Plan = SubscriptionPlan.Monthly,
            Status = SubscriptionStatus.Active,
            StartedAt = startUtc,
            ExpiresAt = startUtc.AddDays(days),
            PaymentProviderTxnId = txnId,
            CreatedByAdmin = false,
            CreatedAt = utcNow,
        };
    }

    /// <summary>Marks Pending subscription as Active after payment confirmation.</summary>
    public void Activate(DateTime utcNow, string? paymentTxnId)
    {
        if (Status != SubscriptionStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Cannot activate subscription in status {Status}.");
        }
        Status = SubscriptionStatus.Active;
        StartedAt = utcNow;
        if (paymentTxnId is not null) PaymentProviderTxnId = paymentTxnId;
    }

    /// <summary>User-initiated cancellation. Active → Cancelled.</summary>
    public void Cancel(DateTime utcNow)
    {
        if (Status != SubscriptionStatus.Active)
        {
            throw new InvalidOperationException(
                $"Cannot cancel subscription in status {Status}.");
        }
        Status = SubscriptionStatus.Cancelled;
        CancelledAt = utcNow;
    }

    /// <summary>FINDINGS V4-015: gói cộng dồn phía sau một gói bị thu hồi ⇒ dời sớm lại đúng phần bị thu hồi.</summary>
    public void ShiftEarlier(TimeSpan by)
    {
        StartedAt -= by;
        ExpiresAt -= by;
    }

    /// <summary>Background-job driven expiry. Active → Expired.</summary>
    public void Expire(DateTime utcNow)
    {
        if (Status != SubscriptionStatus.Active)
        {
            throw new InvalidOperationException(
                $"Cannot expire subscription in status {Status}.");
        }
        Status = SubscriptionStatus.Expired;
    }

    public bool IsCurrentlyActive(DateTime utcNow)
        => Status == SubscriptionStatus.Active && ExpiresAt > utcNow;
}