using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Services.Payments;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.IntegrationTests;

/// <summary>PayPal giả: ghi lại lời gọi, kết quả capture / verify chỉnh được theo test.</summary>
internal sealed class FakePayPalClient : IPayPalClient
{
    public int Creates, Captures;
    public bool Verify = true;
    public string CaptureStatus = "COMPLETED", Currency = "USD", Value = "4.99";
    public string? CustomIdOverride;

    public Task<(string Id, string? ApproveUrl)> CreateOrderAsync(PaymentOrder order, string lang, CancellationToken ct)
    {
        Interlocked.Increment(ref Creates);
        return Task.FromResult(($"PP-{order.Code}", (string?)$"https://www.sandbox.paypal.com/checkoutnow?token=PP-{order.Code}"));
    }

    public Task<PayPalOrderView> CaptureAsync(string providerOrderId, Guid orderId, CancellationToken ct)
    {
        Interlocked.Increment(ref Captures);
        return Task.FromResult(new PayPalOrderView("COMPLETED", $"CAP-{providerOrderId}", CaptureStatus, Currency, Value,
            CustomIdOverride ?? orderId.ToString()));
    }

    public Task<PayPalOrderView> GetOrderAsync(string providerOrderId, CancellationToken ct) => Task.FromResult(PayPalOrderView.Empty);

    public Task<bool> VerifyWebhookAsync(PayPalWebhookHeaders headers, JsonElement evt, CancellationToken ct) => Task.FromResult(Verify);
}

/// <summary>V4-15 (thanh toán P2): PayPal Orders v2 chuyển trang + webhook có xác minh chữ ký.</summary>
[Collection("api")]
public class PayPalPaymentTests
{
    private readonly ViTaleApiFactory _factory;
    public PayPalPaymentTests(ViTaleApiFactory factory) => _factory = factory;

    private static readonly (string, string)[] Enabled =
    [
        ("PAYMENTS_ENABLED", "true"), ("PAYPAL_CLIENT_ID", "cid"), ("PAYPAL_CLIENT_SECRET", "csecret"),
        ("PAYPAL_WEBHOOK_ID", "wh"), ("FrontendUrl", "https://vitale.test"),
    ];

    private (WebApplicationFactory<Program> Host, FakePayPalClient PayPal) NewHost(params (string Key, string Value)[] settings)
    {
        var fake = new FakePayPalClient();
        var host = _factory.WithWebHostBuilder(b =>
        {
            foreach (var (k, v) in settings.Length > 0 ? settings : Enabled) b.UseSetting(k, v);
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<IPayPalClient>();
                s.AddSingleton<IPayPalClient>(fake);
            });
        });
        return (host, fake);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<string?> Code(HttpResponseMessage res) => (await Json(res)).GetProperty("errorCode").GetString();

    private static async Task<string> CreateOrderAsync(HttpClient c)
    {
        var res = await c.PostAsJsonAsync("/api/v1/payments/paypal/orders", new { consent = true, language = "vi" });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await Json(res);
        body.GetProperty("approveUrl").GetString().Should().StartWith("https://www.sandbox.paypal.com/");
        return body.GetProperty("code").GetString()!;
    }

    private Task<PaymentOrder> OrderAsync(string code) =>
        _factory.WithDbAsync(db => db.PaymentOrders.AsNoTracking().SingleAsync(o => o.Code == code));

    private static Task<HttpResponseMessage> Webhook(HttpClient c, object evt) =>
        c.PostAsync("/api/v1/payments/paypal/webhook", new StringContent(JsonSerializer.Serialize(evt), Encoding.UTF8, "application/json"));

    // ── PayPalClient thật: JSON tạo đơn (mục 7.2) ──────────────────────────

    private sealed class RecordingHandler : HttpMessageHandler, IHttpClientFactory
    {
        public List<(HttpRequestMessage Req, string Body)> Requests { get; } = [];
        public Func<HttpRequestMessage, HttpResponseMessage> Respond = _ => new(HttpStatusCode.OK);
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            Requests.Add((req, req.Content is null ? "" : await req.Content.ReadAsStringAsync(ct)));
            return req.RequestUri!.AbsolutePath == "/v1/oauth2/token"
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"access_token":"tok","expires_in":3600}""") }
                : Respond(req);
        }
    }

    private static PaymentOptions Opts() => new(true, 30, 499, 100000, "sandbox", "https://api-m.sandbox.paypal.com",
        "cid", "csecret", "wh", null, "MBBank", null, null, "m@x.com", "https://vitale.test", []);

    [Fact]
    public async Task RealClient_CreateOrder_SendsSpecJson()
    {
        var h = new RecordingHandler
        {
            Respond = _ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"id":"PP1","links":[{"rel":"self","href":"https://s"},{"rel":"payer-action","href":"https://pay"}]}"""),
            },
        };
        var client = new PayPalClient(h, Opts(), NullLogger<PayPalClient>.Instance);
        var order = PaymentOrder.Create(Guid.NewGuid(), Guid.NewGuid(), "paypal", "USD", 499, "vi", DateTime.UtcNow,
            DateTime.UtcNow.AddHours(3), "VTLABCDEFGH", DateTime.UtcNow);

        var (id, url) = await client.CreateOrderAsync(order, "vi", default);

        id.Should().Be("PP1");
        url.Should().Be("https://pay");
        var (req, body) = h.Requests.Single(r => r.Req.RequestUri!.AbsolutePath == "/v2/checkout/orders");
        req.Headers.GetValues("PayPal-Request-Id").Single().Should().Be(order.Id.ToString());
        req.Headers.Authorization!.ToString().Should().Be("Bearer tok");
        var j = JsonDocument.Parse(body).RootElement;
        j.GetProperty("intent").GetString().Should().Be("CAPTURE");
        var pu = j.GetProperty("purchase_units")[0];
        pu.GetProperty("reference_id").GetString().Should().Be("VTLABCDEFGH");
        pu.GetProperty("invoice_id").GetString().Should().Be("VTLABCDEFGH");
        pu.GetProperty("custom_id").GetString().Should().Be(order.Id.ToString());
        pu.GetProperty("description").GetString().Should().Be("ViTale Premium - 30 days");
        pu.GetProperty("amount").GetProperty("currency_code").GetString().Should().Be("USD");
        pu.GetProperty("amount").GetProperty("value").GetString().Should().Be("4.99");
        var ctx = j.GetProperty("payment_source").GetProperty("paypal").GetProperty("experience_context");
        ctx.GetProperty("brand_name").GetString().Should().Be("ViTale");
        ctx.GetProperty("payment_method_preference").GetString().Should().Be("IMMEDIATE_PAYMENT_REQUIRED");
        ctx.GetProperty("shipping_preference").GetString().Should().Be("NO_SHIPPING");
        ctx.GetProperty("user_action").GetString().Should().Be("PAY_NOW");
        ctx.GetProperty("return_url").GetString().Should().Be("https://vitale.test/vi/premium?return=VTLABCDEFGH");
        ctx.GetProperty("cancel_url").GetString().Should().Be("https://vitale.test/vi/premium?cancelled=VTLABCDEFGH");
    }

    [Fact]
    public async Task RealClient_Capture422_FallsBackToGetOrder()
    {
        var oid = Guid.NewGuid();
        var h = new RecordingHandler
        {
            Respond = req => req.Method == HttpMethod.Post
                ? new HttpResponseMessage(HttpStatusCode.UnprocessableEntity) { Content = new StringContent("{}") }
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent($$$"""
                        {"id":"PP1","status":"COMPLETED","purchase_units":[{"custom_id":"{{{oid}}}","payments":{"captures":[
                          {"id":"CAP9","status":"COMPLETED","amount":{"currency_code":"USD","value":"4.99"}}]}}]}
                        """),
                },
        };
        var view = await new PayPalClient(h, Opts(), NullLogger<PayPalClient>.Instance).CaptureAsync("PP1", oid, default);

        view.Should().Be(new PayPalOrderView("COMPLETED", "CAP9", "COMPLETED", "USD", "4.99", oid.ToString()));
        h.Requests.Single(r => r.Req.Method == HttpMethod.Post && r.Req.RequestUri!.AbsolutePath.EndsWith("/capture"))
            .Req.Headers.GetValues("PayPal-Request-Id").Single().Should().Be($"cap-{oid}");
    }

    // ── API ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Offer_And_CreateOrder_Guards()
    {
        var (host, _) = NewHost();
        using var _h = host;
        var (verified, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var (unverified, _) = await ChatTestAuth.RegisteredClientAsync(host, emailVerified: false);

        var offer = await Json(await verified.GetAsync("/api/v1/payments/offer"));
        offer.GetProperty("enabled").GetBoolean().Should().BeTrue();
        offer.GetProperty("eligible").GetBoolean().Should().BeTrue();
        offer.GetProperty("priceUsd").GetString().Should().Be("4.99");
        offer.GetProperty("priceVnd").GetInt32().Should().Be(100000);
        offer.GetProperty("days").GetInt32().Should().Be(30);
        offer.GetProperty("premiumDailyLimit").GetInt32().Should().Be(100);
        offer.GetProperty("premiumUntil").ValueKind.Should().Be(JsonValueKind.Null);

        var noConsent = await verified.PostAsJsonAsync("/api/v1/payments/paypal/orders", new { consent = false, language = "en" });
        noConsent.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Code(noConsent)).Should().Be("PAYMENT_CONSENT_REQUIRED");

        var notEligible = await unverified.PostAsJsonAsync("/api/v1/payments/paypal/orders", new { consent = true, language = "en" });
        notEligible.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await Json(notEligible);
        body.GetProperty("errorCode").GetString().Should().Be("PAYMENT_NOT_ELIGIBLE");
        body.GetProperty("details").GetProperty("reason").GetString().Should().Be("EMAIL_UNVERIFIED");

        var guest = await Json(await host.CreateClient().GetAsync("/api/v1/payments/offer"));
        guest.GetProperty("reason").GetString().Should().Be("LOGIN_REQUIRED");

        var (offHost, _) = NewHost(("PAYMENTS_ENABLED", "false"));
        using var _o = offHost;
        var (offClient, _) = await ChatTestAuth.RegisteredClientAsync(offHost);
        (await Json(await offClient.GetAsync("/api/v1/payments/offer"))).GetProperty("enabled").GetBoolean().Should().BeFalse();
        (await offClient.PostAsJsonAsync("/api/v1/payments/paypal/orders", new { consent = true }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Capture_Completed_Paid_TwiceGrantsOnce()
    {
        var (host, pp) = NewHost();
        using var _h = host;
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = await CreateOrderAsync(c);
        (await OrderAsync(code)).ProviderOrderId.Should().Be($"PP-{code}");

        var first = await Json(await c.PostAsync($"/api/v1/payments/paypal/orders/{code}/capture", null));
        var second = await c.PostAsync($"/api/v1/payments/paypal/orders/{code}/capture", null);

        first.GetProperty("status").GetString().Should().Be("paid");
        first.GetProperty("premiumUntil").GetDateTime().Should().BeAfter(DateTime.UtcNow.AddDays(29));
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        pp.Captures.Should().Be(1); // đơn đã paid ⇒ không gọi PayPal lần 2
        (await _factory.WithDbAsync(db => db.PremiumSubscriptions.CountAsync(s => s.TravelerId == travelerId))).Should().Be(1);
        (await OrderAsync(code)).ProviderPaymentId.Should().Be($"CAP-PP-{code}");
    }

    [Theory]
    [InlineData("4.98", null)]
    [InlineData("4.99", "00000000-0000-0000-0000-000000000000")]
    public async Task Capture_WrongAmountOrCustomId_NotPaid(string value, string? customId)
    {
        var (host, pp) = NewHost();
        using var _h = host;
        pp.Value = value;
        pp.CustomIdOverride = customId;
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = await CreateOrderAsync(c);

        var res = await Json(await c.PostAsync($"/api/v1/payments/paypal/orders/{code}/capture", null));

        res.GetProperty("status").GetString().Should().Be("pending");
        (await _factory.WithDbAsync(db => db.PremiumSubscriptions.CountAsync(s => s.TravelerId == travelerId))).Should().Be(0);
    }

    [Fact]
    public async Task Capture_AfterCustomerCancelled_NotCharged()
    {
        var (host, pp) = NewHost();
        using var _h = host;
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = await CreateOrderAsync(c);
        // Khách bấm huỷ ở PayPal (đơn cancelled) rồi quay lại duyệt ⇒ không gọi capture (không trừ tiền).
        (await Json(await c.PostAsync($"/api/v1/payments/paypal/orders/{code}/cancel", null))).GetProperty("status").GetString().Should().Be("cancelled");

        var res = await Json(await c.PostAsync($"/api/v1/payments/paypal/orders/{code}/capture", null));

        res.GetProperty("status").GetString().Should().Be("cancelled");
        pp.Captures.Should().Be(0);
        (await _factory.WithDbAsync(db => db.PremiumSubscriptions.CountAsync(s => s.TravelerId == travelerId))).Should().Be(0);
    }

    [Fact]
    public async Task Orders_OtherPersons_404_PendingExpired_Cancel_Seen()
    {
        var (host, _) = NewHost();
        using var _h = host;
        var (owner, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var (other, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = await CreateOrderAsync(owner);

        var foreign = await other.GetAsync($"/api/v1/payments/orders/{code}");
        foreign.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Code(foreign)).Should().Be("PAYMENT_ORDER_NOT_FOUND");

        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE payment_orders SET expires_at = now() - interval '1 minute' WHERE code = {code}"));
        (await Json(await owner.GetAsync($"/api/v1/payments/orders/{code}"))).GetProperty("status").GetString().Should().Be("expired");

        var code2 = await CreateOrderAsync(owner);
        (await Json(await owner.PostAsync($"/api/v1/payments/paypal/orders/{code2}/cancel", null)))
            .GetProperty("status").GetString().Should().Be("cancelled");

        (await owner.GetAsync("/api/v1/payments/orders/unseen")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var code3 = await CreateOrderAsync(owner);
        await owner.PostAsync($"/api/v1/payments/paypal/orders/{code3}/capture", null);
        (await Json(await owner.GetAsync("/api/v1/payments/orders/unseen"))).GetProperty("code").GetString().Should().Be(code3);
        (await owner.PostAsync($"/api/v1/payments/orders/{code3}/seen", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await owner.GetAsync("/api/v1/payments/orders/unseen")).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task RateLimit_EleventhCreateInAMinute_429()
    {
        var (host, _) = NewHost();
        using var _h = host;
        var (c, _) = await ChatTestAuth.RegisteredClientAsync(host);
        for (var i = 0; i < 10; i++)
            (await c.PostAsJsonAsync("/api/v1/payments/paypal/orders", new { consent = true })).StatusCode.Should().Be(HttpStatusCode.OK);

        (await c.PostAsJsonAsync("/api/v1/payments/paypal/orders", new { consent = true })).StatusCode.Should().Be((HttpStatusCode)429);
    }

    // ── Webhook (mục 7.4) ──────────────────────────────────────────────────

    [Fact]
    public async Task Webhook_BadSignature_400_NothingRecorded()
    {
        var (host, pp) = NewHost();
        using var _h = host;
        pp.Verify = false;
        var id = $"WH-{Guid.NewGuid():N}";

        (await Webhook(host.CreateClient(), new { id, event_type = "CHECKOUT.ORDER.APPROVED", resource = new { id = "x" } }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _factory.WithDbAsync(db => db.PaymentEvents.CountAsync(e => e.ProviderEventId == id))).Should().Be(0);
    }

    [Fact]
    public async Task Webhook_Approved_CapturesOnce_EvenWhenResent()
    {
        var (host, pp) = NewHost();
        using var _h = host;
        var (c, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = await CreateOrderAsync(c);
        var evt = new { id = $"WH-{Guid.NewGuid():N}", event_type = "CHECKOUT.ORDER.APPROVED", resource = new { id = $"PP-{code}" } };

        (await Webhook(host.CreateClient(), evt)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Webhook(host.CreateClient(), evt)).StatusCode.Should().Be(HttpStatusCode.OK);

        pp.Captures.Should().Be(1);
        (await OrderAsync(code)).Status.Should().Be("paid");
        var ev = await _factory.WithDbAsync(db => db.PaymentEvents.AsNoTracking().SingleAsync(e => e.ProviderEventId == evt.id));
        ev.Outcome.Should().Be("processed");
        ev.EventType.Should().Be("CHECKOUT.ORDER.APPROVED");
    }

    [Fact]
    public async Task Webhook_Denied_Reversed_Refunded_Unmatched()
    {
        var (host, _) = NewHost();
        using var _h = host;
        var (c, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var w = host.CreateClient();

        // DENIED: đơn pending ⇒ failed (tìm theo custom_id).
        var denied = await OrderAsync(await CreateOrderAsync(c));
        (await Webhook(w, new { id = $"WH-{Guid.NewGuid():N}", event_type = "PAYMENT.CAPTURE.DENIED",
            resource = new { id = "CAP-D", status = "DECLINED", custom_id = denied.Id.ToString() } })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await OrderAsync(denied.Code)).Status.Should().Be("failed");

        // REVERSED: đơn paid ⇒ reversed + gói Cancelled (tìm theo id capture).
        var revCode = await CreateOrderAsync(c);
        await c.PostAsync($"/api/v1/payments/paypal/orders/{revCode}/capture", null);
        var rev = await OrderAsync(revCode);
        (await Webhook(w, new { id = $"WH-{Guid.NewGuid():N}", event_type = "PAYMENT.CAPTURE.REVERSED",
            resource = new { id = rev.ProviderPaymentId, status = "REVERSED" } })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await OrderAsync(revCode)).Status.Should().Be("reversed");
        (await _factory.WithDbAsync(db => db.PremiumSubscriptions.AsNoTracking().SingleAsync(s => s.Id == rev.SubscriptionId)))
            .Status.Should().Be(SubscriptionStatus.Cancelled);

        // REFUNDED: đơn paid ⇒ refunded, gói vẫn Active (tìm qua link rel=up tới capture).
        var refCode = await CreateOrderAsync(c);
        await c.PostAsync($"/api/v1/payments/paypal/orders/{refCode}/capture", null);
        var refd = await OrderAsync(refCode);
        (await Webhook(w, new { id = $"WH-{Guid.NewGuid():N}", event_type = "PAYMENT.CAPTURE.REFUNDED",
            resource = new { id = "REFUND-1", status = "COMPLETED",
                links = new[] { new { rel = "up", href = $"https://api.sandbox.paypal.com/v2/payments/captures/{refd.ProviderPaymentId}" } } } }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        var after = await OrderAsync(refCode);
        after.Status.Should().Be("refunded");
        after.RefundedAt.Should().NotBeNull();
        (await _factory.WithDbAsync(db => db.PremiumSubscriptions.AsNoTracking().SingleAsync(s => s.Id == refd.SubscriptionId)))
            .Status.Should().Be(SubscriptionStatus.Active);

        // Không tìm được đơn ⇒ unmatched, vẫn 200.
        var lostId = $"WH-{Guid.NewGuid():N}";
        (await Webhook(w, new { id = lostId, event_type = "PAYMENT.CAPTURE.COMPLETED", resource = new { id = "CAP-NONE", status = "COMPLETED" } }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await _factory.WithDbAsync(db => db.PaymentEvents.AsNoTracking().SingleAsync(e => e.ProviderEventId == lostId)))
            .Outcome.Should().Be("unmatched");
    }
}
