using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Infrastructure.Services.Payments;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Controllers;

/// <summary>
/// V4-15/16: API mua Premium (docs/v4/10-THANH-TOAN-PREMIUM.md mục 6, 7, 8.2). Mọi endpoint trừ <c>offer</c> cần tài khoản đã đăng ký;
/// đơn luôn tìm theo mã <b>và</b> traveler hiện tại (đơn của người khác ⇒ 404).
/// </summary>
[ApiController]
[Route("api/v1/payments")]
public class PaymentsController(PaymentService payments, IPayPalClient paypal, IChatQuotaService quota, ApplicationDbContext db)
    : BaseController
{
    public record CreateOrderRequest(bool Consent, string? Language);

    private PaymentOptions Options => payments.Options;

    private Traveler RegisteredTraveler()
    {
        var t = TryGetTraveler();
        if (t is null || !t.IsRegistered) throw new AppException("LOGIN_REQUIRED", 401, "Sign in to continue.");
        return t;
    }

    private async Task<PaymentOrder> MyOrderAsync(string code, Traveler t, CancellationToken ct) =>
        await db.PaymentOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Code == code.ToUpperInvariant() && o.TravelerId == t.Id, ct)
        ?? throw new AppException("PAYMENT_ORDER_NOT_FOUND", 404, "Order not found.");

    private async Task<object> OrderStateAsync(PaymentOrder o, CancellationToken ct) => new
    {
        code = o.Code,
        provider = o.Provider,
        status = o.Status,
        premiumUntil = await payments.OnlinePremiumUntilAsync(o.TravelerId, ct),
    };

    /// <summary>GET /payments/offer — ẩn danh cũng gọi được.</summary>
    [HttpGet("offer")]
    public async Task<IActionResult> Offer(CancellationToken ct)
    {
        var t = TryGetTraveler();
        var reason = await payments.CheckEligibilityAsync(t, ct);
        var enabled = Options.Enabled && reason != "DISABLED";
        return Ok(new
        {
            enabled,
            priceUsd = Options.PriceUsd,
            priceVnd = Options.PriceVnd,
            days = Options.Days,
            eligible = enabled && reason is null,
            reason = enabled ? reason : null,
            premiumUntil = t is { IsRegistered: true } ? await payments.OnlinePremiumUntilAsync(t.Id, ct) : null,
            premiumDailyLimit = quota.PremiumDailyLimit,
        });
    }

    /// <summary>Kiểm chung trước khi tạo đơn (7.2 bước 1) ⇒ traveler + ngôn ngữ đã chuẩn hoá.</summary>
    private async Task<(Traveler T, string Lang)> CheckCanBuyAsync(CreateOrderRequest body, CancellationToken ct)
    {
        if (!Options.Enabled) throw new AppException("NOT_FOUND", 404, "Not found.");
        var t = RegisteredTraveler();
        if (await payments.CheckEligibilityAsync(t, ct) is { } reason)
        {
            if (reason == "DISABLED") throw new AppException("NOT_FOUND", 404, "Not found.");
            throw new AppException("PAYMENT_NOT_ELIGIBLE", 403, "You can't buy Premium right now.", new { reason });
        }
        if (!body.Consent) throw new AppException("PAYMENT_CONSENT_REQUIRED", 400, "Please tick the consent box.");
        return (t, body.Language == "vi" ? "vi" : "en");
    }

    /// <summary>POST /payments/paypal/orders ⇒ { code, approveUrl }.</summary>
    [HttpPost("paypal/orders")]
    public async Task<IActionResult> CreatePayPalOrder([FromBody] CreateOrderRequest body, CancellationToken ct)
    {
        var (t, lang) = await CheckCanBuyAsync(body, ct);
        var order = await payments.CreateOrderAsync(t, t.LinkedAccountId!.Value, PaymentOrder.Providers.PayPal, lang, DateTime.UtcNow, ct);
        string? approveUrl = null;
        try
        {
            var (providerOrderId, url) = await paypal.CreateOrderAsync(order, lang, ct);
            approveUrl = url;
            await db.PaymentOrders.Where(o => o.Id == order.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.ProviderOrderId, providerOrderId), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<PaymentsController>>()
                .LogError(ex, "PayPal create order failed for {Code}", order.Code);
        }
        if (approveUrl is null)
        {
            await payments.TrySetStatusAsync(order.Id, PaymentOrder.Statuses.Failed, [PaymentOrder.Statuses.Pending], ct);
            throw new AppException("PAYMENT_PROVIDER_ERROR", 502, "Payment provider is unavailable. Please try again.");
        }
        return Ok(new { code = order.Code, approveUrl });
    }

    /// <summary>
    /// POST /payments/vietqr/orders (V4-16, mục 8.2): còn đơn SePay pending chưa hết hạn ⇒ trả lại đơn đó (tránh khách chuyển 2 mã).
    /// Chưa cấu hình tài khoản nhận / bí mật webhook ⇒ 404 (đơn tạo ra sẽ không bao giờ được xác nhận).
    /// </summary>
    [HttpPost("vietqr/orders")]
    public async Task<IActionResult> CreateVietQrOrder([FromBody] CreateOrderRequest body, CancellationToken ct)
    {
        var (t, lang) = await CheckCanBuyAsync(body, ct);
        if (Options.VietQrAccountNo is not { } acc || Options.SepayWebhookSecret is null) throw new AppException("NOT_FOUND", 404, "Not found.");
        var now = DateTime.UtcNow;
        var order = await db.PaymentOrders.AsNoTracking()
                        .Where(o => o.TravelerId == t.Id && o.Provider == PaymentOrder.Providers.Sepay
                                    && o.Status == PaymentOrder.Statuses.Pending && o.ExpiresAt > now)
                        .OrderByDescending(o => o.CreatedAt).FirstOrDefaultAsync(ct)
                    ?? await payments.CreateOrderAsync(t, t.LinkedAccountId!.Value, PaymentOrder.Providers.Sepay, lang, now, ct);
        static string E(string s) => Uri.EscapeDataString(s);
        return Ok(new
        {
            code = order.Code,
            amount = order.AmountMinor,
            bankName = "MB Bank",
            accountNo = acc,
            accountName = Options.VietQrAccountName,
            content = order.Code,
            qrImageUrl = $"https://vietqr.app/img?acc={E(acc)}&bank={E(Options.VietQrBank)}&amount={order.AmountMinor}&des={E(order.Code)}&template=compact",
            expiresAt = order.ExpiresAt,
        });
    }

    /// <summary>POST /payments/paypal/orders/{code}/capture — trang return gọi; lặp an toàn.</summary>
    [HttpPost("paypal/orders/{code}/capture")]
    public async Task<IActionResult> Capture(string code, CancellationToken ct)
    {
        var t = RegisteredTraveler();
        var order = await MyOrderAsync(code, t, ct);
        if (order.Provider != PaymentOrder.Providers.PayPal) throw new AppException("PAYMENT_ORDER_NOT_FOUND", 404, "Order not found.");
        await payments.PayPalCaptureAsync(order, ct);
        return Ok(await OrderStateAsync(await MyOrderAsync(code, t, ct), ct));
    }

    /// <summary>POST /payments/paypal/orders/{code}/cancel — khách bấm huỷ ở PayPal: pending ⇒ cancelled.</summary>
    [HttpPost("paypal/orders/{code}/cancel")]
    public async Task<IActionResult> Cancel(string code, CancellationToken ct)
    {
        var t = RegisteredTraveler();
        var order = await MyOrderAsync(code, t, ct);
        await payments.TrySetStatusAsync(order.Id, PaymentOrder.Statuses.Cancelled, [PaymentOrder.Statuses.Pending], ct);
        return Ok(await OrderStateAsync(await MyOrderAsync(code, t, ct), ct));
    }

    /// <summary>GET /payments/orders/unseen — đơn đã trả mà chưa chiếu hiệu ứng (mới nhất) hoặc 204.</summary>
    [HttpGet("orders/unseen")]
    public async Task<IActionResult> Unseen(CancellationToken ct)
    {
        var t = RegisteredTraveler();
        var order = await db.PaymentOrders.AsNoTracking()
            .Where(o => o.TravelerId == t.Id && o.Status == PaymentOrder.Statuses.Paid && o.SeenAt == null)
            .OrderByDescending(o => o.PaidAt).FirstOrDefaultAsync(ct);
        return order is null ? NoContent() : Ok(await OrderStateAsync(order, ct));
    }

    /// <summary>GET /payments/orders/{code} — FE hỏi 3 giây/lần. Đơn pending quá hạn ⇒ expired (đánh dấu lười).</summary>
    [HttpGet("orders/{code}")]
    public async Task<IActionResult> Get(string code, CancellationToken ct)
    {
        var t = RegisteredTraveler();
        var order = await MyOrderAsync(code, t, ct);
        if (order.Status == PaymentOrder.Statuses.Pending && order.ExpiresAt < DateTime.UtcNow)
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE payment_orders SET status = 'expired' WHERE id = {order.Id} AND status = 'pending' AND expires_at < now()", ct);
            order = await MyOrderAsync(code, t, ct);
        }
        return Ok(await OrderStateAsync(order, ct));
    }

    /// <summary>POST /payments/orders/{code}/seen — FE đã chiếu hiệu ứng.</summary>
    [HttpPost("orders/{code}/seen")]
    public async Task<IActionResult> Seen(string code, CancellationToken ct)
    {
        var t = RegisteredTraveler();
        var order = await MyOrderAsync(code, t, ct);
        await db.PaymentOrders.Where(o => o.Id == order.Id && o.SeenAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.SeenAt, DateTime.UtcNow), ct);
        return NoContent();
    }
}
