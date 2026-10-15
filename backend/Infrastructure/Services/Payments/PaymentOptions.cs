using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Payments;

/// <summary>
/// V4-14: cấu hình thanh toán (docs/v4/10-THANH-TOAN-PREMIUM.md mục 5), đọc 1 lần lúc khởi động.
/// <c>PAYMENTS_ENABLED=true</c> mà thiếu bí mật PayPal ⇒ log Error 1 lần và coi như tắt (không làm app lỗi khởi động).
/// </summary>
public sealed record PaymentOptions(
    bool Enabled, int Days, int PriceUsdCents, int PriceVnd,
    string PayPalEnv, string PayPalBaseUrl, string? PayPalClientId, string? PayPalClientSecret, string? PayPalWebhookId,
    string? SepayWebhookSecret, string VietQrBank, string? VietQrAccountNo, string? VietQrAccountName,
    string NotifyEmail, string FrontendUrl, IReadOnlyList<string> TestEmails)
{
    /// <summary>Giá USD dạng PayPal cần: "4.99" (Invariant, 2 chữ số thập phân).</summary>
    public string PriceUsd => (PriceUsdCents / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    public static PaymentOptions From(IConfiguration c, ILogger logger)
    {
        string? S(string k) => string.IsNullOrWhiteSpace(c[k]) ? null : c[k]!.Trim();
        var env = S("PAYPAL_ENV") ?? "sandbox";
        var o = new PaymentOptions(
            Enabled: string.Equals(S("PAYMENTS_ENABLED"), "true", StringComparison.OrdinalIgnoreCase),
            Days: c.GetValue<int?>("PREMIUM_DAYS") ?? 30,
            PriceUsdCents: c.GetValue<int?>("PREMIUM_PRICE_USD_CENTS") ?? 499,
            PriceVnd: c.GetValue<int?>("PREMIUM_PRICE_VND") ?? 100000,
            PayPalEnv: env,
            PayPalBaseUrl: env == "live" ? "https://api-m.paypal.com" : "https://api-m.sandbox.paypal.com",
            PayPalClientId: S("PAYPAL_CLIENT_ID"),
            PayPalClientSecret: S("PAYPAL_CLIENT_SECRET"),
            PayPalWebhookId: S("PAYPAL_WEBHOOK_ID"),
            SepayWebhookSecret: S("SEPAY_WEBHOOK_SECRET"),
            VietQrBank: S("VIETQR_BANK") ?? "MBBank",
            VietQrAccountNo: S("VIETQR_ACCOUNT_NO"),
            VietQrAccountName: S("VIETQR_ACCOUNT_NAME"),
            NotifyEmail: S("PAYMENT_NOTIFY_EMAIL") ?? S("REQUESTS_NOTIFY_EMAIL") ?? "vitale.vietnam@gmail.com",
            FrontendUrl: (S("FrontendUrl") ?? "http://localhost:3000").TrimEnd('/'),
            TestEmails: (S("PAYMENTS_TEST_EMAILS") ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(e => e.ToLowerInvariant()).ToList());

        // PayPal là cổng làm trước (D8) ⇒ thiếu bí mật PayPal thì tắt hẳn; SePay tự kiểm bí mật của nó ở webhook (V4-16).
        var missing = new[] { ("PAYPAL_CLIENT_ID", o.PayPalClientId), ("PAYPAL_CLIENT_SECRET", o.PayPalClientSecret), ("PAYPAL_WEBHOOK_ID", o.PayPalWebhookId) }
            .Where(x => x.Item2 is null).Select(x => x.Item1).ToList();
        if (o.Enabled && missing.Count > 0)
        {
            logger.LogError("PAYMENTS_ENABLED=true but {Missing} not set — payments disabled", string.Join(", ", missing));
            return o with { Enabled = false };
        }
        return o;
    }
}
