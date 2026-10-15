using System.Text.Json;
using Domain.Entities;

namespace Infrastructure.Services.Payments;

/// <summary>V4-15: gọi REST PayPal (không SDK). Interface để test thay bằng bản giả.</summary>
public interface IPayPalClient
{
    /// <summary>Tạo order PayPal (mục 7.2) ⇒ id order PayPal + link khách duyệt (payer-action, rồi approve; null nếu không có).</summary>
    Task<(string Id, string? ApproveUrl)> CreateOrderAsync(PaymentOrder order, string lang, CancellationToken ct);

    /// <summary>Capture (mục 7.3 bước 2–3): HTTP không 2xx ⇒ đọc lại order bằng GET.</summary>
    Task<PayPalOrderView> CaptureAsync(string providerOrderId, Guid orderId, CancellationToken ct);

    Task<PayPalOrderView> GetOrderAsync(string providerOrderId, CancellationToken ct);

    /// <summary>Xác minh chữ ký webhook qua API PayPal (mục 7.4 bước 2) — chỉ true khi <c>verification_status == "SUCCESS"</c>.</summary>
    Task<bool> VerifyWebhookAsync(PayPalWebhookHeaders headers, JsonElement evt, CancellationToken ct);
}
