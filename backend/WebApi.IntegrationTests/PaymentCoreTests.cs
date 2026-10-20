using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Persistence;
using Infrastructure.Services.Payments;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V4-14 (thanh toán P1): mã đơn, điều kiện mua, tạo đơn, cấp Premium cộng dồn đúng 1 lần.</summary>
[Collection("api")]
public class PaymentCoreTests
{
    private readonly ViTaleApiFactory _factory;
    public PaymentCoreTests(ViTaleApiFactory factory) => _factory = factory;

    private static readonly (string, string)[] Enabled =
    [
        ("PAYMENTS_ENABLED", "true"), ("PAYPAL_CLIENT_ID", "cid"), ("PAYPAL_CLIENT_SECRET", "csecret"),
        ("PAYPAL_WEBHOOK_ID", "wh"), ("SEPAY_WEBHOOK_SECRET", "sepay"), ("VIETQR_ACCOUNT_NO", "0123456789"),
        ("VIETQR_ACCOUNT_NAME", "NGUYEN VAN A"),
    ];

    private WebApplicationFactory<Program> Host(params (string Key, string Value)[] settings) =>
        _factory.WithWebHostBuilder(b => { foreach (var (k, v) in settings) b.UseSetting(k, v); });

    private static async Task<T> InScope<T>(WebApplicationFactory<Program> host, Func<PaymentService, ApplicationDbContext, Task<T>> f)
    {
        using var scope = host.Services.CreateScope();
        return await f(scope.ServiceProvider.GetRequiredService<PaymentService>(), scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    /// <summary>Tài khoản + traveler đã đăng ký; trả traveler (đọc lại từ DB) và email.</summary>
    private async Task<(Traveler Traveler, PassportAccount Account)> MemberAsync(bool verified = true, string? email = null)
    {
        _ = _factory.CreateClient();
        return await _factory.WithDbAsync(async db =>
        {
            var account = PassportAccount.CreateWithEmailPassword(email ?? $"itest-pay-{Guid.NewGuid():N}@example.com", "x", "Pay");
            if (verified) account.MarkEmailVerified();
            var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
            traveler.LinkAccount(account.Id);
            db.PassportAccounts.Add(account);
            db.Travelers.Add(traveler);
            await db.SaveChangesAsync();
            return (traveler, account);
        });
    }

    [Fact]
    public void PaymentCode_Format()
    {
        var re = new Regex("^VTL[23456789A-HJKMNP-Z]{8}$");
        for (var i = 0; i < 1000; i++) re.IsMatch(PaymentCode.New()).Should().BeTrue();
    }

    [Fact]
    public async Task Eligibility_Reasons()
    {
        using var host = Host(Enabled);
        var anon = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        var (unverified, _) = await MemberAsync(verified: false);
        var (owner, _) = await MemberAsync();
        var (ok, _) = await MemberAsync();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var model = Character.CreateEmpty($"Pay {Guid.NewGuid():N}"[..20], null, null, "");
            model.AttachFile("https://r2.example/models/pay-test.glb", "models/pay-test.glb", 2048, DateTime.UtcNow);
            db.Characters.Add(model);
            var doll = Product.Create($"Doll {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
            doll.SetModel(model.Id);
            db.Products.Add(doll);
            await db.SaveChangesAsync();
            var token = (await scope.ServiceProvider.GetRequiredService<ITokenService>().GenerateTokensAsync(doll.Id, 1, "itest", null))[0].Token;
            await scope.ServiceProvider.GetRequiredService<IDollOwnershipService>().ClaimAsync(owner.Id, token, null, default);
        }

        (await InScope(host, (s, _) => s.CheckEligibilityAsync(null, default))).Should().Be("LOGIN_REQUIRED");
        (await InScope(host, (s, _) => s.CheckEligibilityAsync(anon, default))).Should().Be("LOGIN_REQUIRED");
        (await InScope(host, (s, _) => s.CheckEligibilityAsync(unverified, default))).Should().Be("EMAIL_UNVERIFIED");
        (await InScope(host, (s, _) => s.CheckEligibilityAsync(owner, default))).Should().Be("OWNS_DOLL");
        (await InScope(host, (s, _) => s.CheckEligibilityAsync(ok, default))).Should().BeNull();

        using var off = Host(("PAYMENTS_ENABLED", "false"));
        (await InScope(off, (s, _) => s.CheckEligibilityAsync(ok, default))).Should().Be("DISABLED");
    }

    [Fact]
    public async Task CreateOrder_PayPalUsd3h_SepayVnd30m()
    {
        using var host = Host(Enabled);
        var (t, a) = await MemberAsync();
        var now = DateTime.UtcNow;

        var pp = await InScope(host, (s, _) => s.CreateOrderAsync(t, a.Id, "paypal", "en", now, default));
        var qr = await InScope(host, (s, _) => s.CreateOrderAsync(t, a.Id, "sepay", "vi", now, default));

        pp.Currency.Should().Be("USD"); pp.AmountMinor.Should().Be(499); pp.ExpiresAt.Should().BeCloseTo(now.AddHours(3), TimeSpan.FromSeconds(1));
        qr.Currency.Should().Be("VND"); qr.AmountMinor.Should().Be(100000); qr.ExpiresAt.Should().BeCloseTo(now.AddMinutes(30), TimeSpan.FromSeconds(1));
        pp.Status.Should().Be(PaymentOrder.Statuses.Pending);
        pp.Product.Should().Be("premium_30d");
        pp.ConsentAt.Should().Be(now);
        pp.Code.Should().NotBe(qr.Code);
    }

    [Fact]
    public async Task MarkPaid_TwiceInParallel_GrantsOnce()
    {
        using var host = Host(Enabled);
        var (t, a) = await MemberAsync();
        var order = await InScope(host, (s, _) => s.CreateOrderAsync(t, a.Id, "sepay", "vi", DateTime.UtcNow, default));

        var results = await Task.WhenAll(
            InScope(host, (s, _) => s.MarkPaidAndGrantAsync(order.Id, 100000, "txn-a", null, default)),
            InScope(host, (s, _) => s.MarkPaidAndGrantAsync(order.Id, 100000, "txn-b", null, default)));

        results.Count(r => r).Should().Be(1);
        var subs = await _factory.WithDbAsync(db => db.PremiumSubscriptions.CountAsync(x => x.TravelerId == t.Id));
        subs.Should().Be(1);
        var saved = await _factory.WithDbAsync(db => db.PaymentOrders.AsNoTracking().SingleAsync(x => x.Id == order.Id));
        saved.Status.Should().Be(PaymentOrder.Statuses.Paid);
        saved.SubscriptionId.Should().NotBeNull();
        saved.PaidAmountMinor.Should().Be(100000);
    }

    [Fact]
    public async Task MarkPaid_WithTenDaysLeft_StacksThirtyDays_AndQuotaIsPremium()
    {
        using var host = Host(Enabled);
        var (t, a) = await MemberAsync();
        var oldExpiry = DateTime.UtcNow.AddDays(10);
        await _factory.WithDbAsync(async db =>
        {
            db.PremiumSubscriptions.Add(PremiumSubscription.CreatePaid(t.Id, DateTime.UtcNow.AddDays(-20), 30, "old-txn", DateTime.UtcNow));
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE premium_subscriptions SET expires_at = {oldExpiry} WHERE traveler_id = {t.Id}");
            return 0;
        });
        var order = await InScope(host, (s, _) => s.CreateOrderAsync(t, a.Id, "paypal", "en", DateTime.UtcNow, default));

        (await InScope(host, (s, _) => s.MarkPaidAndGrantAsync(order.Id, 499, "cap-1", null, default))).Should().BeTrue();

        var newest = await _factory.WithDbAsync(db => db.PremiumSubscriptions.AsNoTracking()
            .Where(x => x.TravelerId == t.Id && x.PaymentProviderTxnId == "cap-1").SingleAsync());
        newest.Status.Should().Be(SubscriptionStatus.Active);
        newest.StartedAt.Should().BeCloseTo(oldExpiry, TimeSpan.FromMilliseconds(1));
        newest.ExpiresAt.Should().BeCloseTo(oldExpiry.AddDays(30), TimeSpan.FromMilliseconds(1));

        using var scope = host.Services.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GenerateJwt(t.Id, a.Email, true));
        var quota = await client.GetFromJsonAsync<JsonElement>("/api/v1/chat/quota");
        quota.GetProperty("mode").GetString().Should().Be("premium");
    }

    [Fact]
    public async Task MarkPaid_CancelledOrder_ReturnsFalse_NoGrant()
    {
        using var host = Host(Enabled);
        var (t, a) = await MemberAsync();
        var order = await InScope(host, (s, _) => s.CreateOrderAsync(t, a.Id, "paypal", "en", DateTime.UtcNow, default));
        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE payment_orders SET status = 'cancelled' WHERE id = {order.Id}"));

        (await InScope(host, (s, _) => s.MarkPaidAndGrantAsync(order.Id, 499, "cap-x", null, default))).Should().BeFalse();
        (await _factory.WithDbAsync(db => db.PremiumSubscriptions.CountAsync(x => x.TravelerId == t.Id))).Should().Be(0);
    }

    [Fact]
    public async Task TestEmails_OnlyListedCanBuy()
    {
        var local = $"itest-tester-{Guid.NewGuid():N}";
        using var host = Host([.. Enabled, ("PAYMENTS_TEST_EMAILS", $" {local}@x.com , other@x.com")]);
        var (tester, _) = await MemberAsync(email: $"{local.ToUpperInvariant()}@X.com");
        var (stranger, _) = await MemberAsync();

        (await InScope(host, (s, _) => s.CheckEligibilityAsync(tester, default))).Should().BeNull();
        (await InScope(host, (s, _) => s.CheckEligibilityAsync(stranger, default))).Should().Be("DISABLED");
        (await InScope(host, (s, _) => s.CheckEligibilityAsync(null, default))).Should().Be("DISABLED", "FINDINGS V4-014: khách chưa đăng nhập không thấy nút mua khi đang thử");
    }

    [Fact]
    public async Task EnabledButMissingPayPalSecret_StartsAndIsDisabled()
    {
        using var host = Host([.. Enabled.Where(x => x.Item1 != "PAYPAL_CLIENT_ID"), ("PAYPAL_CLIENT_ID", "")]);
        var (ok, _) = await MemberAsync();

        (await host.CreateClient().GetAsync("/api/v1/health")).IsSuccessStatusCode.Should().BeTrue();
        (await InScope(host, (s, _) => s.CheckEligibilityAsync(ok, default))).Should().Be("DISABLED");
    }
}
