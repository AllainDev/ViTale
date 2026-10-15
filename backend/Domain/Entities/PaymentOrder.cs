namespace Domain.Entities;

/// <summary>
/// V4-14: 1 đơn mua Premium 30 ngày (PayPal hoặc chuyển khoản QR qua SePay) — docs/v4/10-THANH-TOAN-PREMIUM.md mục 4.1.
/// Trạng thái chỉ đổi bằng câu SQL có điều kiện (PaymentService) ⇒ an toàn khi webhook và trang return chạy cùng lúc.
/// </summary>
public class PaymentOrder
{
    /// <summary>Mục 4.3 — lưu đúng chữ thường.</summary>
    public static class Statuses
    {
        public const string Pending = "pending";
        public const string Expired = "expired";
        public const string Cancelled = "cancelled";
        public const string Failed = "failed";
        public const string Underpaid = "underpaid";
        public const string Paid = "paid";
        public const string Refunded = "refunded";
        public const string Reversed = "reversed";
    }

    public static class Providers
    {
        public const string PayPal = "paypal";
        public const string Sepay = "sepay";
    }

    public const string PremiumProduct = "premium_30d";

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public Guid TravelerId { get; private set; }
    public Guid AccountId { get; private set; }
    public string Provider { get; private set; } = string.Empty;
    public string Product { get; private set; } = PremiumProduct;
    public string Currency { get; private set; } = string.Empty;
    public int AmountMinor { get; private set; }
    public string Status { get; private set; } = Statuses.Pending;
    public string? ProviderOrderId { get; private set; }
    public string? ProviderPaymentId { get; private set; }
    public int? PaidAmountMinor { get; private set; }
    public string Language { get; private set; } = "en";
    public DateTime ConsentAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public DateTime? SeenAt { get; private set; }
    public DateTime? RefundedAt { get; private set; }
    public Guid? SubscriptionId { get; private set; }
    public string? ManagerNote { get; private set; }

    private PaymentOrder() { }

    public static PaymentOrder Create(Guid travelerId, Guid accountId, string provider, string currency, int amountMinor,
        string language, DateTime consentAt, DateTime expiresAt, string code, DateTime utcNow) => new()
    {
        Id = Guid.CreateVersion7(),
        Code = code,
        TravelerId = travelerId,
        AccountId = accountId,
        Provider = provider,
        Product = PremiumProduct,
        Currency = currency,
        AmountMinor = amountMinor,
        Status = Statuses.Pending,
        Language = language == "vi" ? "vi" : "en",
        ConsentAt = consentAt,
        CreatedAt = utcNow,
        ExpiresAt = expiresAt,
    };

    /// <summary>Id order PayPal sau khi tạo ở PayPal (P2).</summary>
    public void SetProviderOrderId(string providerOrderId) => ProviderOrderId = providerOrderId;
}
