using System.Text.Json;

namespace Infrastructure.Services.Payments;

/// <summary>
/// V4-15: phần order PayPal (Orders v2) mà ViTale dùng — lấy từ <c>purchase_units[0]</c> và <c>purchase_units[0].payments.captures[0]</c>.
/// <see cref="CustomId"/>: ở capture, thiếu thì ở purchase unit ([SANDBOX] — vị trí thật ghi ở FINDINGS sau khi thử).
/// </summary>
public sealed record PayPalOrderView(
    string? Status, string? CaptureId, string? CaptureStatus, string? Currency, string? Value, string? CustomId)
{
    public static readonly PayPalOrderView Empty = new(null, null, null, null, null, null);

    public static PayPalOrderView Parse(JsonElement order)
    {
        string? Str(JsonElement e, string name) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        static JsonElement First(JsonElement e, string name) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var a) && a.ValueKind == JsonValueKind.Array && a.GetArrayLength() > 0
                ? a[0] : default;

        var pu = First(order, "purchase_units");
        var capture = pu.ValueKind == JsonValueKind.Object && pu.TryGetProperty("payments", out var p) ? First(p, "captures") : default;
        var amount = capture.ValueKind == JsonValueKind.Object && capture.TryGetProperty("amount", out var a) ? a : default;
        return new PayPalOrderView(
            Str(order, "status"), Str(capture, "id"), Str(capture, "status"),
            Str(amount, "currency_code"), Str(amount, "value"),
            Str(capture, "custom_id") ?? Str(pu, "custom_id"));
    }
}

/// <summary>V4-15: 5 header PayPal gửi kèm webhook (mục 7.4 bước 2).</summary>
public sealed record PayPalWebhookHeaders(
    string? AuthAlgo, string? CertUrl, string? TransmissionId, string? TransmissionSig, string? TransmissionTime);
