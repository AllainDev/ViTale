using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Payments;

/// <summary>
/// V4-15: PayPal REST (Orders v2 + verify webhook) qua HttpClient tên "PayPal" (timeout 20 giây) — docs/v4/10-THANH-TOAN-PREMIUM.md 7.1–7.4.
/// Singleton (giữ access token tới <c>expires_in − 60</c> giây). Không log thân request/response hay bí mật; lỗi chỉ log status + <c>Paypal-Debug-Id</c>.
/// </summary>
public sealed class PayPalClient(IHttpClientFactory httpFactory, PaymentOptions options, ILogger<PayPalClient> logger) : IPayPalClient
{
    private static readonly JsonSerializerOptions Json = new(); // giữ nguyên tên khoá snake_case
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _token;
    private DateTime _tokenUntil;

    private HttpClient Http() => httpFactory.CreateClient("PayPal");

    private async Task<string> TokenAsync(CancellationToken ct)
    {
        await _tokenLock.WaitAsync(ct);
        try
        {
            if (_token is not null && DateTime.UtcNow < _tokenUntil) return _token;
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{options.PayPalBaseUrl}/v1/oauth2/token")
            {
                Content = new FormUrlEncodedContent([new("grant_type", "client_credentials")]),
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes($"{options.PayPalClientId}:{options.PayPalClientSecret}")));
            using var res = await SendAsync(req, ct);
            res.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
            _token = doc.RootElement.GetProperty("access_token").GetString()!;
            _tokenUntil = DateTime.UtcNow.AddSeconds(doc.RootElement.GetProperty("expires_in").GetInt32() - 60);
            return _token;
        }
        finally { _tokenLock.Release(); }
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        var res = await Http().SendAsync(req, ct);
        if (!res.IsSuccessStatusCode)
            logger.LogWarning("PayPal {Method} {Path} => {Status} (debug_id {DebugId})", req.Method, req.RequestUri?.AbsolutePath,
                (int)res.StatusCode, res.Headers.TryGetValues("Paypal-Debug-Id", out var ids) ? ids.FirstOrDefault() : null);
        return res;
    }

    private async Task<HttpRequestMessage> AuthedAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var req = new HttpRequestMessage(method, options.PayPalBaseUrl + path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(ct));
        if (body is not null) req.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");
        return req;
    }

    public async Task<(string Id, string? ApproveUrl)> CreateOrderAsync(PaymentOrder order, string lang, CancellationToken ct)
    {
        var value = (order.AmountMinor / 100m).ToString("0.00", CultureInfo.InvariantCulture);
        var page = $"{options.FrontendUrl}/{lang}/premium";
        var body = new
        {
            intent = "CAPTURE",
            purchase_units = new[]
            {
                new
                {
                    reference_id = order.Code,
                    custom_id = order.Id.ToString(),
                    invoice_id = order.Code,
                    description = $"ViTale Premium - {options.Days} days",
                    amount = new { currency_code = "USD", value },
                },
            },
            payment_source = new
            {
                paypal = new
                {
                    experience_context = new
                    {
                        brand_name = "ViTale",
                        payment_method_preference = "IMMEDIATE_PAYMENT_REQUIRED",
                        shipping_preference = "NO_SHIPPING",
                        user_action = "PAY_NOW",
                        return_url = $"{page}?return={order.Code}",
                        cancel_url = $"{page}?cancelled={order.Code}",
                    },
                },
            },
        };
        using var req = await AuthedAsync(HttpMethod.Post, "/v2/checkout/orders", body, ct);
        req.Headers.Add("PayPal-Request-Id", order.Id.ToString());
        using var res = await SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;
        string? Link(string rel) => root.TryGetProperty("links", out var links)
            ? links.EnumerateArray().Where(l => l.GetProperty("rel").GetString() == rel).Select(l => l.GetProperty("href").GetString()).FirstOrDefault()
            : null;
        return (root.GetProperty("id").GetString()!, Link("payer-action") ?? Link("approve"));
    }

    public async Task<PayPalOrderView> CaptureAsync(string providerOrderId, Guid orderId, CancellationToken ct)
    {
        using var req = await AuthedAsync(HttpMethod.Post, $"/v2/checkout/orders/{Uri.EscapeDataString(providerOrderId)}/capture", new { }, ct);
        req.Headers.Add("PayPal-Request-Id", $"cap-{orderId}");
        using var res = await SendAsync(req, ct);
        // 409/422/lỗi khác: không dựa vào mã lỗi (chưa xác minh đủ) — đọc lại order (7.3 bước 3).
        if (!res.IsSuccessStatusCode) return await GetOrderAsync(providerOrderId, ct);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        return PayPalOrderView.Parse(doc.RootElement);
    }

    public async Task<PayPalOrderView> GetOrderAsync(string providerOrderId, CancellationToken ct)
    {
        using var req = await AuthedAsync(HttpMethod.Get, $"/v2/checkout/orders/{Uri.EscapeDataString(providerOrderId)}", null, ct);
        using var res = await SendAsync(req, ct);
        if (!res.IsSuccessStatusCode) return PayPalOrderView.Empty;
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        return PayPalOrderView.Parse(doc.RootElement);
    }

    public async Task<bool> VerifyWebhookAsync(PayPalWebhookHeaders h, JsonElement evt, CancellationToken ct)
    {
        if (options.PayPalWebhookId is null || h.TransmissionId is null || h.TransmissionSig is null) return false;
        var body = new
        {
            auth_algo = h.AuthAlgo,
            cert_url = h.CertUrl,
            transmission_id = h.TransmissionId,
            transmission_sig = h.TransmissionSig,
            transmission_time = h.TransmissionTime,
            webhook_id = options.PayPalWebhookId,
            webhook_event = evt,
        };
        using var req = await AuthedAsync(HttpMethod.Post, "/v1/notifications/verify-webhook-signature", body, ct);
        using var res = await SendAsync(req, ct);
        if (!res.IsSuccessStatusCode) return false;
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        return doc.RootElement.TryGetProperty("verification_status", out var s) && s.GetString() == "SUCCESS";
    }
}
