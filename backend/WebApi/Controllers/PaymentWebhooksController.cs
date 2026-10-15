using System.Text.Json;
using Domain.Entities;
using Infrastructure.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>
/// V4-15/16: webhook nhà cung cấp thanh toán (PayPal, SePay) — không cookie/JWT. Chỉ server đánh dấu "đã trả", sau khi xác minh chữ ký.
/// Ghi event (outcome null) TRƯỚC khi xử lý, cập nhật outcome SAU ⇒ lỗi giữa chừng ⇒ 500 ⇒ PayPal gửi lại ⇒ xử lý lại.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/payments")]
public class PaymentWebhooksController(PaymentService payments, IPayPalClient paypal, ILogger<PaymentWebhooksController> logger)
    : ControllerBase
{
    private string? Header(string name) => Request.Headers.TryGetValue(name, out var v) ? v.ToString() : null;

    /// <summary>POST /payments/paypal/webhook (mục 7.4).</summary>
    [HttpPost("paypal/webhook")]
    public async Task<IActionResult> PayPal(CancellationToken ct)
    {
        Request.EnableBuffering();
        string raw;
        using (var reader = new StreamReader(Request.Body, leaveOpen: true)) raw = await reader.ReadToEndAsync(ct);

        JsonDocument doc;
        try { doc = JsonDocument.Parse(raw); }
        catch (JsonException) { return BadRequest(); }
        using (doc)
        {
            var evt = doc.RootElement;
            var headers = new PayPalWebhookHeaders(Header("PAYPAL-AUTH-ALGO"), Header("PAYPAL-CERT-URL"),
                Header("PAYPAL-TRANSMISSION-ID"), Header("PAYPAL-TRANSMISSION-SIG"), Header("PAYPAL-TRANSMISSION-TIME"));
            if (!await paypal.VerifyWebhookAsync(headers, evt, ct))
            {
                logger.LogWarning("PayPal webhook signature verification failed (transmission {TransmissionId})", headers.TransmissionId);
                return BadRequest();
            }

            var eventId = evt.TryGetProperty("id", out var id) ? id.GetString() : null;
            var eventType = evt.TryGetProperty("event_type", out var et) ? et.GetString() : null;
            if (string.IsNullOrEmpty(eventId) || string.IsNullOrEmpty(eventType)) return BadRequest();

            var (ev, done) = await payments.RecordEventAsync(PaymentOrder.Providers.PayPal, eventId, eventType, raw, ct);
            if (done) return Ok();
            try
            {
                var (outcome, orderId) = await payments.HandlePayPalEventAsync(evt, ct);
                await payments.SetEventOutcomeAsync(ev.Id, outcome, orderId, ct);
                return Ok();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "PayPal webhook {EventId} ({EventType}) processing failed — PayPal will retry", eventId, eventType);
                return StatusCode(500);
            }
        }
    }

    /// <summary>
    /// POST /payments/sepay/webhook (mục 8.3): HMAC trên byte gốc, lệch giờ ≤ 300 giây; sai ⇒ 401.
    /// Đã ghi nhận ⇒ luôn 200 với thân đúng <c>{"success": true}</c> (thân khác ⇒ SePay gửi lại).
    /// </summary>
    [HttpPost("sepay/webhook")]
    public async Task<IActionResult> Sepay(CancellationToken ct)
    {
        Request.EnableBuffering();
        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms, ct);
        var raw = ms.ToArray();

        if (payments.Options.SepayWebhookSecret is not { } secret
            || !SepaySignature.IsValid(Header("X-SePay-Signature"), Header("X-SePay-Timestamp"), raw, secret, DateTimeOffset.UtcNow))
        {
            logger.LogWarning("SePay webhook signature/timestamp invalid (secret set: {HasSecret})", payments.Options.SepayWebhookSecret is not null);
            return Unauthorized();
        }

        JsonDocument doc;
        try { doc = JsonDocument.Parse(raw); }
        catch (JsonException) { return BadRequest(); }
        using (doc)
        {
            var tx = doc.RootElement;
            var id = tx.ValueKind == JsonValueKind.Object && tx.TryGetProperty("id", out var v)
                ? v.ValueKind switch { JsonValueKind.Number => v.GetRawText(), JsonValueKind.String => v.GetString(), _ => null }
                : null;
            if (string.IsNullOrEmpty(id)) return BadRequest();

            await payments.HandleSepayAsync(tx, System.Text.Encoding.UTF8.GetString(raw), id, ct);
            return Content("""{"success": true}""", "application/json");
        }
    }
}
