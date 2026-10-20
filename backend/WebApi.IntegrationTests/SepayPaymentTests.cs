using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Services.Payments;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebApi.IntegrationTests;

/// <summary>V4-16 (thanh toán P3): chuyển khoản QR MB Bank, webhook SePay (HMAC, chống trùng, khớp mã + số tiền).</summary>
[Collection("api")]
public class SepayPaymentTests
{
    internal const string Secret = "sepay-test-secret";
    internal const string Account = "0123456789";
    private static long _nextId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 10;
    private readonly ViTaleApiFactory _factory;
    public SepayPaymentTests(ViTaleApiFactory factory) => _factory = factory;

    private WebApplicationFactory<Program> Host() => _factory.WithWebHostBuilder(b =>
    {
        foreach (var (k, v) in new[]
                 {
                     ("PAYMENTS_ENABLED", "true"), ("PAYPAL_CLIENT_ID", "cid"), ("PAYPAL_CLIENT_SECRET", "cs"), ("PAYPAL_WEBHOOK_ID", "wh"),
                     ("SEPAY_WEBHOOK_SECRET", Secret), ("VIETQR_ACCOUNT_NO", Account), ("VIETQR_ACCOUNT_NAME", "NGUYEN VAN A"),
                 })
            b.UseSetting(k, v);
        b.ConfigureTestServices(s => { s.RemoveAll<IPayPalClient>(); s.AddSingleton<IPayPalClient>(new FakePayPalClient()); });
    });

    private static string Sign(string ts, byte[] body) =>
        "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret),
            (byte[])[.. Encoding.UTF8.GetBytes($"{ts}."), .. body])).ToLowerInvariant();

    internal static long NewId() => Interlocked.Increment(ref _nextId);

    internal static object Tx(long id, string? code, int amount, string content = "", string account = Account, string type = "in") => new
    {
        id, gateway = "MBBank", transactionDate = "2026-10-15 10:00:00", accountNumber = account, code,
        content, transferType = type, transferAmount = amount, referenceCode = $"FT{id}",
    };

    internal static async Task<HttpResponseMessage> PostWebhook(HttpClient c, object payload, string? signature = null, long? ts = null)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(payload);
        var t = (ts ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds()).ToString();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/sepay/webhook") { Content = new ByteArrayContent(body) };
        req.Content.Headers.ContentType = new("application/json");
        req.Headers.Add("X-SePay-Timestamp", t);
        req.Headers.Add("X-SePay-Signature", signature ?? Sign(t, body));
        return await c.SendAsync(req);
    }

    internal static async Task<JsonElement> NewQrOrder(HttpClient c)
    {
        var res = await c.PostAsJsonAsync("/api/v1/payments/vietqr/orders", new { consent = true, language = "vi" });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<PaymentOrder> OrderAsync(string code) => _factory.WithDbAsync(db => db.PaymentOrders.AsNoTracking().SingleAsync(o => o.Code == code));
    private Task<string?> OutcomeAsync(long id) => _factory.WithDbAsync(db => db.PaymentEvents.AsNoTracking()
        .Where(e => e.Provider == "sepay" && e.ProviderEventId == id.ToString()).Select(e => e.Outcome).SingleAsync());
    private Task<int> SubsAsync(Guid travelerId) => _factory.WithDbAsync(db => db.PremiumSubscriptions.CountAsync(s => s.TravelerId == travelerId));

    [Fact]
    public void Signature_Rules()
    {
        var body = Encoding.UTF8.GetBytes("""{"id":1}""");
        var now = DateTimeOffset.UtcNow;
        var ts = now.ToUnixTimeSeconds().ToString();
        var sig = Sign(ts, body);

        SepaySignature.IsValid(sig, ts, body, Secret, now).Should().BeTrue();
        SepaySignature.IsValid(sig[..^1] + (sig[^1] == 'a' ? 'b' : 'a'), ts, body, Secret, now).Should().BeFalse();
        SepaySignature.IsValid(sig, ts, body, Secret, now.AddSeconds(301)).Should().BeFalse();
        SepaySignature.IsValid(sig, ts, Encoding.UTF8.GetBytes("""{"id":2}"""), Secret, now).Should().BeFalse();
        SepaySignature.IsValid(null, ts, body, Secret, now).Should().BeFalse();
        SepaySignature.IsValid(sig, null, body, Secret, now).Should().BeFalse();
    }

    [Fact]
    public async Task VietQrOrder_Shape_ReusesPending_NewAfterExpiry()
    {
        using var host = Host();
        var (c, _) = await ChatTestAuth.RegisteredClientAsync(host);

        var a = await NewQrOrder(c);
        var b = await NewQrOrder(c);
        var code = a.GetProperty("code").GetString()!;

        b.GetProperty("code").GetString().Should().Be(code);
        a.GetProperty("amount").GetInt32().Should().Be(100000);
        a.GetProperty("bankName").GetString().Should().Be("MB Bank");
        a.GetProperty("accountNo").GetString().Should().Be(Account);
        a.GetProperty("accountName").GetString().Should().Be("NGUYEN VAN A");
        a.GetProperty("content").GetString().Should().Be(code);
        a.GetProperty("qrImageUrl").GetString().Should()
            .Be($"https://vietqr.app/img?acc={Account}&bank=MBBank&amount=100000&des={code}&template=compact");
        a.GetProperty("expiresAt").GetDateTime().Should().BeCloseTo(DateTime.UtcNow.AddMinutes(30), TimeSpan.FromMinutes(1));

        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE payment_orders SET expires_at = now() - interval '1 minute' WHERE code = {code}"));
        (await NewQrOrder(c)).GetProperty("code").GetString().Should().NotBe(code);
    }

    [Fact]
    public async Task Webhook_BadSignature_401_NothingRecorded()
    {
        using var host = Host();
        var id = NewId();

        (await PostWebhook(host.CreateClient(), Tx(id, "VTLAAAAAAAA", 100000), signature: "sha256=00")).StatusCode
            .Should().Be(HttpStatusCode.Unauthorized);
        (await PostWebhook(host.CreateClient(), Tx(id, "VTLAAAAAAAA", 100000), ts: DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 301)).StatusCode
            .Should().Be(HttpStatusCode.Unauthorized);
        (await _factory.WithDbAsync(db => db.PaymentEvents.CountAsync(e => e.Provider == "sepay" && e.ProviderEventId == id.ToString())))
            .Should().Be(0);
    }

    [Fact]
    public async Task Webhook_Paid_ExactBody_ResentOnce_SecondTransferDuplicate()
    {
        using var host = Host();
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = (await NewQrOrder(c)).GetProperty("code").GetString()!;
        var w = host.CreateClient();
        var id = NewId();

        var res = await PostWebhook(w, Tx(id, code, 100000));
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await res.Content.ReadAsStringAsync()).Should().Be("""{"success": true}""");
        (await OrderAsync(code)).Status.Should().Be("paid");
        (await OutcomeAsync(id)).Should().Be("processed");

        (await PostWebhook(w, Tx(id, code, 100000))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await SubsAsync(travelerId)).Should().Be(1);

        var id2 = NewId();
        (await PostWebhook(w, Tx(id2, code, 100000))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await OutcomeAsync(id2)).Should().Be("duplicate_payment");
        (await SubsAsync(travelerId)).Should().Be(1);
    }

    [Fact]
    public async Task Webhook_Underpaid_ThenTopUp_Paid_Overpaid_Noted()
    {
        using var host = Host();
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        var w = host.CreateClient();

        var code = (await NewQrOrder(c)).GetProperty("code").GetString()!;
        var under = NewId();
        await PostWebhook(w, Tx(under, code, 90000));
        (await OrderAsync(code)).Status.Should().Be("underpaid");
        (await OutcomeAsync(under)).Should().Be("underpaid");
        (await SubsAsync(travelerId)).Should().Be(0);
        await PostWebhook(w, Tx(NewId(), code, 100000));
        (await OrderAsync(code)).Status.Should().Be("paid");

        var code2 = (await NewQrOrder(c)).GetProperty("code").GetString()!;
        await PostWebhook(w, Tx(NewId(), code2, 120000));
        var over = await OrderAsync(code2);
        over.Status.Should().Be("paid");
        over.ManagerNote.Should().Contain("Thừa 20000");
    }

    [Fact]
    public async Task Webhook_CodeInContent_Unmatched_Ignored_ExpiredStillPaid()
    {
        using var host = Host();
        var (c, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var w = host.CreateClient();

        var code = (await NewQrOrder(c)).GetProperty("code").GetString()!;
        await PostWebhook(w, Tx(NewId(), null, 100000, content: $"chuyen tien {code.ToLowerInvariant()} cam on"));
        (await OrderAsync(code)).Status.Should().Be("paid");

        var lost = NewId();
        (await PostWebhook(w, Tx(lost, null, 100000, content: "chuyen tien"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await OutcomeAsync(lost)).Should().Be("unmatched");

        var other = NewId();
        await PostWebhook(w, Tx(other, "VTLAAAAAAAA", 100000, account: "999"));
        (await OutcomeAsync(other)).Should().Be("ignored");
        var outTx = NewId();
        await PostWebhook(w, Tx(outTx, "VTLAAAAAAAA", 100000, type: "out"));
        (await OutcomeAsync(outTx)).Should().Be("ignored");

        var code2 = (await NewQrOrder(c)).GetProperty("code").GetString()!;
        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE payment_orders SET status = 'expired', expires_at = now() - interval '1 hour' WHERE code = {code2}"));
        await PostWebhook(w, Tx(NewId(), code2, 100000));
        (await OrderAsync(code2)).Status.Should().Be("paid");
    }

    [Fact]
    public async Task Webhook_SepayCodeWrong_CodeInContentWins()
    {
        using var host = Host();
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        var w = host.CreateClient();
        var code = (await NewQrOrder(c)).GetProperty("code").GetString()!;

        // SePay tách nhầm mã (dính mã tham chiếu ngân hàng) nhưng nội dung có đúng mã đơn.
        var id = NewId();
        await PostWebhook(w, Tx(id, code + "FT123", 100000, content: $"{code} FT123 chuyen tien"));

        (await OutcomeAsync(id)).Should().Be("processed");
        (await OrderAsync(code)).Status.Should().Be("paid");
        (await SubsAsync(travelerId)).Should().Be(1);
    }
}
