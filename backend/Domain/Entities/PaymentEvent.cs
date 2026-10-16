namespace Domain.Entities;

/// <summary>
/// V4-14: 1 sự kiện từ nhà cung cấp (webhook PayPal / giao dịch SePay) — mục 4.2. Unique (provider, provider_event_id)
/// ⇒ webhook gửi lặp chỉ ghi 1 lần. <see cref="Outcome"/> null = đã nhận, chưa xử lý xong (gửi lại sau lỗi ⇒ xử lý lại).
/// </summary>
public class PaymentEvent
{
    public static class Outcomes
    {
        public const string Processed = "processed";
        public const string Ignored = "ignored";
        public const string Unmatched = "unmatched";
        public const string Underpaid = "underpaid";
        public const string DuplicatePayment = "duplicate_payment";
        public const string Resolved = "resolved";
    }

    public Guid Id { get; private set; }
    public string Provider { get; private set; } = string.Empty;
    public string ProviderEventId { get; private set; } = string.Empty;
    public string EventType { get; private set; } = string.Empty;
    public Guid? OrderId { get; private set; }
    public string? Outcome { get; private set; }
    public int? AmountMinor { get; private set; }
    public string? Currency { get; private set; }
    public string Payload { get; private set; } = "{}";
    public DateTime ReceivedAt { get; private set; }

    private PaymentEvent() { }

    public static PaymentEvent Create(string provider, string providerEventId, string eventType, string payloadJson,
        DateTime utcNow, Guid? orderId = null, int? amountMinor = null, string? currency = null, string? outcome = null) => new()
    {
        Id = Guid.CreateVersion7(),
        Provider = provider,
        ProviderEventId = providerEventId,
        EventType = eventType,
        OrderId = orderId,
        Outcome = outcome,
        AmountMinor = amountMinor,
        Currency = currency,
        Payload = payloadJson,
        ReceivedAt = utcNow,
    };

    public void SetOutcome(string outcome, Guid? orderId = null)
    {
        Outcome = outcome;
        if (orderId is not null) OrderId = orderId;
    }
}
