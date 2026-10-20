using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Infrastructure.Services.Payments;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.IntegrationTests;

/// <summary>V4-17 (thanh toán P4): thư biên nhận EN/VI + thư Manager, "bản online" trong "Búp bê của tôi".</summary>
[Collection("api")]
public class PaymentEmailTests
{
    private const string ConsentEn = "I want my Premium access to start immediately. I understand I can cancel within 14 days and receive a refund for the unused days.";
    private const string ConsentVi = "Tôi muốn dùng Premium ngay. Tôi hiểu rằng có thể huỷ trong 14 ngày và được hoàn tiền cho số ngày chưa dùng.";
    private readonly ViTaleApiFactory _factory;
    public PaymentEmailTests(ViTaleApiFactory factory) => _factory = factory;

    private sealed class CapturingEmail(IConfiguration cfg, bool fail) : SmtpEmailService(cfg, NullLogger<SmtpEmailService>.Instance)
    {
        public ConcurrentQueue<(string To, string Subject, string Body)> Sent { get; } = new();

        protected override Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
        {
            if (fail) throw new InvalidOperationException("SMTP connect failed (test)");
            Sent.Enqueue((toEmail, subject, htmlBody));
            return Task.FromResult(true);
        }
    }

    private (WebApplicationFactory<Program> Host, CapturingEmail Email) NewHost(bool failSmtp = false)
    {
        var host = _factory.WithWebHostBuilder(b =>
        {
            foreach (var (k, v) in new[]
                     {
                         ("PAYMENTS_ENABLED", "true"), ("PAYPAL_CLIENT_ID", "cid"), ("PAYPAL_CLIENT_SECRET", "cs"), ("PAYPAL_WEBHOOK_ID", "wh"),
                         ("SEPAY_WEBHOOK_SECRET", SepayPaymentTests.Secret), ("VIETQR_ACCOUNT_NO", SepayPaymentTests.Account),
                     })
                b.UseSetting(k, v);
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<IPayPalClient>();
                s.AddSingleton<IPayPalClient>(new FakePayPalClient());
                s.RemoveAll<IEmailService>();
                s.AddSingleton<IEmailService>(sp => new CapturingEmail(sp.GetRequiredService<IConfiguration>(), failSmtp));
            });
        });
        _ = host.CreateClient();
        return (host, (CapturingEmail)host.Services.GetRequiredService<IEmailService>());
    }

    private static string VnTime(DateTime utc) => utc.AddHours(7).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) + " (GMT+7)";

    private Task<string> AccountEmailAsync(Guid travelerId) => _factory.WithDbAsync(db =>
        db.Travelers.Where(t => t.Id == travelerId).Join(db.PassportAccounts, t => t.LinkedAccountId, a => a.Id, (_, a) => a.Email).SingleAsync());

    /// <summary>Tạo đơn QR + webhook đủ 100000 ⇒ mã đơn.</summary>
    private static async Task<string> BuyAsync(WebApplicationFactory<Program> host, HttpClient c)
    {
        var code = (await SepayPaymentTests.NewQrOrder(c)).GetProperty("code").GetString()!;
        (await SepayPaymentTests.PostWebhook(host.CreateClient(), SepayPaymentTests.Tx(SepayPaymentTests.NewId(), code, 100000)))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        return code;
    }

    private static async Task<JsonElement> OnlinePassAsync(HttpClient c)
    {
        var res = await c.GetAsync("/api/v1/me/dolls");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        return json.TryGetProperty("onlinePass", out var p) ? p : default;
    }

    [Fact]
    public async Task Paid_SendsReceiptInOrderLanguage_AndManagerNotice()
    {
        var (host, mail) = NewHost();
        using var _ = host;
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = await BuyAsync(host, c);
        var to = await AccountEmailAsync(travelerId);
        var until = await _factory.WithDbAsync(db => db.PremiumSubscriptions.Where(s => s.TravelerId == travelerId).Select(s => s.ExpiresAt).SingleAsync());

        var receipt = mail.Sent.Where(m => m.To == to).Should().ContainSingle().Subject;
        receipt.Subject.Should().Be($"ViTale Premium — Đã nhận thanh toán ({code})");
        receipt.Body.Should().Contain(code).And.Contain("100.000 đ").And.Contain("Chuyển khoản MB Bank")
            .And.Contain(VnTime(until)).And.Contain(ConsentVi).And.Contain("/vi/contact").And.NotContain("{{");

        var manager = mail.Sent.Where(m => m.Subject == $"[ViTale] Đơn {code} đã thanh toán").Should().ContainSingle().Subject;
        manager.Body.Should().Contain($"/admin/payments?code={code}").And.Contain(to).And.NotContain("{{");
    }

    [Fact]
    public async Task Overpaid_ManagerNoticeSaysRefundTheExtra()
    {
        var (host, mail) = NewHost();
        using var _h = host;
        var (c, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = (await SepayPaymentTests.NewQrOrder(c)).GetProperty("code").GetString()!;

        await SepayPaymentTests.PostWebhook(host.CreateClient(), SepayPaymentTests.Tx(SepayPaymentTests.NewId(), code, 150000));

        mail.Sent.Where(m => m.Subject == $"[ViTale] Đơn {code} đã thanh toán").Should().ContainSingle()
            .Subject.Body.Should().Contain("Chuyển thừa 50.000 đ");
    }

    [Fact]
    public async Task SmtpThrows_OrderStillPaid_Webhook200()
    {
        var (host, _) = NewHost(failSmtp: true);
        using var h = host;
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = await BuyAsync(host, c);

        (await _factory.WithDbAsync(db => db.PaymentOrders.Where(o => o.Code == code).Select(o => o.Status).SingleAsync())).Should().Be("paid");
        (await _factory.WithDbAsync(db => db.PremiumSubscriptions.CountAsync(s => s.TravelerId == travelerId))).Should().Be(1);
    }

    [Fact]
    public async Task Unmatched_ManagerNotice_WithoutTransferContentOrAmount()
    {
        var (host, mail) = NewHost();
        using var _ = host;
        const string secret = "NOIDUNGKHACHGHI";

        (await SepayPaymentTests.PostWebhook(host.CreateClient(),
                SepayPaymentTests.Tx(SepayPaymentTests.NewId(), null, 123456, content: $"chuyen tien {secret}")))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var notice = mail.Sent.Should().ContainSingle().Subject;
        notice.Subject.Should().Be("[ViTale] Giao dịch chưa khớp");
        notice.Body.Should().Contain("/admin/payments?tab=unmatched").And.NotContain(secret).And.NotContain("123456").And.NotContain("123.456");
    }

    [Fact]
    public async Task Resend_AfterCrashBeforeOutcome_IsProcessed_NotDuplicate()
    {
        var (host, mail) = NewHost();
        using var _ = host;
        var (c, _) = await ChatTestAuth.RegisteredClientAsync(host);
        var code = (await SepayPaymentTests.NewQrOrder(c)).GetProperty("code").GetString()!;
        var id = SepayPaymentTests.NewId();
        await SepayPaymentTests.PostWebhook(host.CreateClient(), SepayPaymentTests.Tx(id, code, 100000));
        // Giả lập: lần trước đã cấp nhưng lỗi trước khi ghi outcome ⇒ SePay gửi lại cùng id.
        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE payment_events SET outcome = NULL WHERE provider = 'sepay' AND provider_event_id = {id.ToString()}"));

        (await SepayPaymentTests.PostWebhook(host.CreateClient(), SepayPaymentTests.Tx(id, code, 100000))).StatusCode.Should().Be(HttpStatusCode.OK);

        (await _factory.WithDbAsync(db => db.PaymentEvents.Where(e => e.Provider == "sepay" && e.ProviderEventId == id.ToString())
            .Select(e => e.Outcome).SingleAsync())).Should().Be("processed");
        mail.Sent.Should().NotContain(m => m.Subject.Contains("Chuyển trùng"));
    }

    [Fact]
    public async Task ReceiptTemplates_RenderFully_EnAndVi()
    {
        var (host, mail) = NewHost();
        using var _ = host;
        var paid = new DateTime(2026, 10, 15, 3, 0, 0, DateTimeKind.Utc);

        await mail.SendPaymentReceiptAsync("en@example.com", "en", "VTLABCDEFGH", "4.99 USD", "PayPal", paid, paid.AddDays(30));
        await mail.SendPaymentReceiptAsync("vi@example.com", "vi", "VTLABCDEFGH", "100.000 đ", "Chuyển khoản MB Bank", paid, paid.AddDays(30));

        var en = mail.Sent.Single(m => m.To == "en@example.com");
        en.Subject.Should().Be("ViTale Premium — Payment received (VTLABCDEFGH)");
        en.Body.Should().Contain(ConsentEn).And.Contain("4.99 USD").And.Contain("15/10/2026 10:00 (GMT+7)")
            .And.Contain("14/11/2026 10:00 (GMT+7)").And.Contain("/en/contact").And.Contain("/terms#premium").And.Contain("Account help").And.NotContain("{{");
        var vi = mail.Sent.Single(m => m.To == "vi@example.com");
        vi.Body.Should().Contain(ConsentVi).And.Contain("Hỗ trợ tài khoản").And.Contain("/terms#premium").And.NotContain("{{");
    }

    [Fact]
    public async Task MyDolls_OnlinePass_NullThenActiveThenExpired_HiddenWhenOwnsQrDoll()
    {
        var (host, _) = NewHost();
        using var h = host;
        var (c, travelerId) = await ChatTestAuth.RegisteredClientAsync(host);

        (await OnlinePassAsync(c)).ValueKind.Should().BeOneOf(JsonValueKind.Null, JsonValueKind.Undefined);

        await BuyAsync(host, c);
        var until = await _factory.WithDbAsync(db => db.PremiumSubscriptions.Where(s => s.TravelerId == travelerId).Select(s => s.ExpiresAt).SingleAsync());
        var nangTam = await _factory.WithDbAsync(db => db.Products.Where(p => p.Slug == "nang-tam").Select(p => (Guid?)p.Id).FirstOrDefaultAsync());
        var pass = await OnlinePassAsync(c);
        pass.GetProperty("status").GetString().Should().Be("active");
        pass.GetProperty("expiresAt").GetDateTime().ToUniversalTime().Should().BeCloseTo(until, TimeSpan.FromSeconds(1));
        (pass.GetProperty("productId").ValueKind == JsonValueKind.Null ? (Guid?)null : pass.GetProperty("productId").GetGuid()).Should().Be(nangTam);

        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE premium_subscriptions SET expires_at = now() - interval '1 day' WHERE traveler_id = {travelerId}"));
        (await OnlinePassAsync(c)).GetProperty("status").GetString().Should().Be("expired");

        // Có búp bê QR ⇒ không hiện bản online, danh sách búp bê như cũ.
        var (owner, ownerId) = await ChatTestAuth.RegisteredClientAsync(host);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var model = Character.CreateEmpty($"Pay {Guid.NewGuid():N}"[..20], null, null, "");
            model.AttachFile("https://r2.example/models/pay-test.glb", "models/pay-test.glb", 2048, DateTime.UtcNow);
            db.Characters.Add(model);
            var doll = Product.Create($"Doll {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
            doll.SetModel(model.Id);
            db.Products.Add(doll);
            db.PremiumSubscriptions.Add(PremiumSubscription.CreatePaid(ownerId, DateTime.UtcNow, 30, $"txn-{Guid.NewGuid():N}", DateTime.UtcNow));
            await db.SaveChangesAsync();
            var token = (await scope.ServiceProvider.GetRequiredService<ITokenService>().GenerateTokensAsync(doll.Id, 1, "itest", null))[0].Token;
            await scope.ServiceProvider.GetRequiredService<IDollOwnershipService>().ClaimAsync(ownerId, token, null, default);
        }
        var res = await (await owner.GetAsync("/api/v1/me/dolls")).Content.ReadFromJsonAsync<JsonElement>();
        res.GetProperty("dolls").GetArrayLength().Should().Be(1);
        (res.TryGetProperty("onlinePass", out var op) ? op.ValueKind : JsonValueKind.Undefined)
            .Should().BeOneOf(JsonValueKind.Null, JsonValueKind.Undefined);
    }
}
