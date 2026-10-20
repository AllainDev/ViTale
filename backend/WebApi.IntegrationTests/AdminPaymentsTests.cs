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
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.IntegrationTests;

/// <summary>V4-20 (thanh toán P7): trang "Thanh toán" của Manager — đơn, giao dịch chưa khớp, kích hoạt tay, hoàn tiền.</summary>
[Collection("api")]
public class AdminPaymentsTests
{
    private const string Base = "/api/v1/admin/payments";
    private readonly ViTaleApiFactory _factory;
    public AdminPaymentsTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>Không gửi thư thật khi kích hoạt tay (thư biên nhận / thư Manager).</summary>
    private sealed class NoEmail(IConfiguration cfg) : SmtpEmailService(cfg, NullLogger<SmtpEmailService>.Instance)
    {
        protected override Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct) => Task.FromResult(true);
    }

    private WebApplicationFactory<Program> Host() => _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
    {
        s.RemoveAll<IEmailService>();
        s.AddSingleton<IEmailService>(sp => new NoEmail(sp.GetRequiredService<IConfiguration>()));
    }));

    private async Task<T> InScope<T>(WebApplicationFactory<Program> host, Func<PaymentService, ApplicationDbContext, Task<T>> f)
    {
        using var scope = host.Services.CreateScope();
        return await f(scope.ServiceProvider.GetRequiredService<PaymentService>(), scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    private Task<(Traveler T, PassportAccount A)> MemberAsync() => _factory.WithDbAsync(async db =>
    {
        var a = PassportAccount.CreateWithEmailPassword($"itest-adminpay-{Guid.NewGuid():N}@example.com", "x", "Pay Admin");
        a.MarkEmailVerified();
        db.PassportAccounts.Add(a);
        var t = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        t.LinkAccount(a.Id);
        db.Travelers.Add(t);
        await db.SaveChangesAsync();
        return (t, a);
    });

    private async Task<PaymentOrder> OrderAsync(WebApplicationFactory<Program> host, string provider)
    {
        var (t, a) = await MemberAsync();
        return await InScope(host, (s, _) => s.CreateOrderAsync(t, a.Id, provider, "vi", DateTime.UtcNow, default));
    }

    private async Task<PaymentOrder> PaidOrderAsync(WebApplicationFactory<Program> host, string provider)
    {
        var o = await OrderAsync(host, provider);
        (await InScope(host, (s, _) => s.MarkPaidAndGrantAsync(o.Id, o.AmountMinor, $"itest-{Guid.NewGuid():N}", null, default))).Should().BeTrue();
        return await Db(db => db.PaymentOrders.AsNoTracking().SingleAsync(x => x.Id == o.Id));
    }

    private Task<T> Db<T>(Func<ApplicationDbContext, Task<T>> f) => _factory.WithDbAsync(f);

    private Task<PaymentEvent> EventAsync(string outcome, int amount = 100000, string content = "chuyen tien") => Db(async db =>
    {
        var id = $"{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}{Random.Shared.Next(1000, 9999)}";
        var ev = PaymentEvent.Create("sepay", id, "transfer_in", JsonSerializer.Serialize(new { id, content, transferAmount = amount }),
            DateTime.UtcNow, amountMinor: amount, currency: "VND", outcome: outcome);
        db.PaymentEvents.Add(ev);
        await db.SaveChangesAsync();
        return ev;
    });

    private Task<int> AuditCountAsync(string action, string entityId) =>
        Db(db => db.StaffAuditLogs.CountAsync(l => l.Action == action && l.EntityId == entityId));

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Admin_403_Manager_200()
    {
        using var host = Host();
        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Admin);
        var (manager, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Manager);

        (await admin.GetAsync($"{Base}/orders")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await manager.GetAsync($"{Base}/orders")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Grant_Pending_Paid_WithAudit_ThenConflict_NoteRequired()
    {
        using var host = Host();
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Manager);
        var order = await OrderAsync(host, "sepay");

        (await m.PostAsJsonAsync($"{Base}/orders/{order.Code}/grant", new { note = " " })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var res = await m.PostAsJsonAsync($"{Base}/orders/{order.Code.ToLowerInvariant()}/grant", new { note = "Khách gửi biên lai qua Zalo" });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Json(res)).GetProperty("status").GetString().Should().Be("paid");
        (await Db(db => db.PremiumSubscriptions.CountAsync(s => s.TravelerId == order.TravelerId))).Should().Be(1);
        (await AuditCountAsync("payment.manual_grant", order.Code)).Should().Be(1);

        var again = await m.PostAsJsonAsync($"{Base}/orders/{order.Code}/grant", new { note = "lần 2" });
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Json(again)).GetProperty("errorCode").GetString().Should().Be("PAYMENT_INVALID_STATE");

        // 1 nhân viên kích hoạt tay đơn thứ 2 (provider_payment_id UNIQUE không được trùng).
        var second = await OrderAsync(host, "sepay");
        (await m.PostAsJsonAsync($"{Base}/orders/{second.Code}/grant", new { note = "đơn 2" })).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Assign_ByCode_ByEmail_Validation()
    {
        using var host = Host();
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Manager);

        var order = await OrderAsync(host, "sepay");
        var ev1 = await EventAsync("unmatched");
        (await m.PostAsJsonAsync($"{Base}/events/{ev1.Id}/assign", new { code = order.Code, email = "a@b.c", note = "x" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await m.PostAsJsonAsync($"{Base}/events/{ev1.Id}/assign", new { note = "x" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await m.PostAsJsonAsync($"{Base}/events/{ev1.Id}/assign", new { code = order.Code, note = "Khách ghi sai nội dung" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await Db(db => db.PaymentOrders.Where(o => o.Id == order.Id).Select(o => o.Status).SingleAsync())).Should().Be("paid");
        (await Db(db => db.PaymentEvents.Where(e => e.Id == ev1.Id).Select(e => e.Outcome).SingleAsync())).Should().Be("resolved");

        // Giao dịch đã xử lý ⇒ không gán lại; đơn đã trả ⇒ 409 PAYMENT_ALREADY_PAID.
        (await m.PostAsJsonAsync($"{Base}/events/{ev1.Id}/assign", new { code = order.Code, note = "x" })).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var ev2 = await EventAsync("duplicate_payment");
        var paidAgain = await m.PostAsJsonAsync($"{Base}/events/{ev2.Id}/assign", new { code = order.Code, note = "x" });
        paidAgain.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Json(paidAgain)).GetProperty("errorCode").GetString().Should().Be("PAYMENT_ALREADY_PAID");

        // Theo email: khách chưa từng tạo đơn ⇒ tạo đơn mới đúng cổng + tiền, đã trả, có gói.
        var (t, a) = await MemberAsync();
        (await m.PostAsJsonAsync($"{Base}/events/{ev2.Id}/assign", new { email = "nobody-" + a.Email, note = "x" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        var byEmail = await m.PostAsJsonAsync($"{Base}/events/{ev2.Id}/assign", new { email = a.Email.ToUpperInvariant(), note = "Khách chuyển khoản trước khi tạo đơn" });
        byEmail.StatusCode.Should().Be(HttpStatusCode.OK);
        var created = await Db(db => db.PaymentOrders.AsNoTracking().SingleAsync(o => o.TravelerId == t.Id));
        created.Provider.Should().Be("sepay");
        created.Currency.Should().Be("VND");
        created.Status.Should().Be("paid");
        created.ProviderPaymentId.Should().Be(ev2.ProviderEventId);
        created.ManagerNote.Should().StartWith($"Tạo tay từ giao dịch {ev2.ProviderEventId}");
        (await Db(db => db.PremiumSubscriptions.CountAsync(s => s.TravelerId == t.Id && s.Status == SubscriptionStatus.Active))).Should().Be(1);
    }

    [Fact]
    public async Task Refunded_RevokeOrKeep_NoteRequired()
    {
        using var host = Host();
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Manager);
        var revoke = await PaidOrderAsync(host, "sepay");
        var keep = await PaidOrderAsync(host, "paypal");

        (await m.PostAsJsonAsync($"{Base}/orders/{revoke.Code}/refunded", new { revokePremium = true })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await m.PostAsJsonAsync($"{Base}/orders/{revoke.Code}/refunded", new { note = "Đổi ý trong 14 ngày", revokePremium = true }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await m.PostAsJsonAsync($"{Base}/orders/{keep.Code}/refunded", new { note = "Trả trùng, hoàn 1 lần", revokePremium = false }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var r = await Db(db => db.PaymentOrders.AsNoTracking().SingleAsync(o => o.Id == revoke.Id));
        r.Status.Should().Be("refunded");
        r.RefundedAt.Should().NotBeNull();
        (await Db(db => db.PremiumSubscriptions.Where(s => s.Id == revoke.SubscriptionId).Select(s => s.Status).SingleAsync()))
            .Should().Be(SubscriptionStatus.Cancelled);
        (await Db(db => db.PremiumSubscriptions.Where(s => s.Id == keep.SubscriptionId).Select(s => s.Status).SingleAsync()))
            .Should().Be(SubscriptionStatus.Active);
        (await AuditCountAsync("payment.mark_refunded", revoke.Code)).Should().Be(1);
        (await m.PostAsJsonAsync($"{Base}/orders/{revoke.Code}/refunded", new { note = "lần 2", revokePremium = false }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task RevokeAfterPayPalRefund_MiddleOfStack_PullsLaterPremiumBack()
    {
        using var host = Host();
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Manager);
        var (t, a) = await MemberAsync();
        var codes = new List<PaymentOrder>();
        for (var i = 0; i < 3; i++)
        {
            var o = await InScope(host, (s, _) => s.CreateOrderAsync(t, a.Id, "paypal", "vi", DateTime.UtcNow, default));
            (await InScope(host, (s, _) => s.MarkPaidAndGrantAsync(o.Id, o.AmountMinor, $"itest-{Guid.NewGuid():N}", null, default))).Should().BeTrue();
            codes.Add(await Db(db => db.PaymentOrders.AsNoTracking().SingleAsync(x => x.Id == o.Id)));
        }
        var subs = await Db(db => db.PremiumSubscriptions.AsNoTracking().Where(s => s.TravelerId == t.Id).OrderBy(s => s.StartedAt).ToListAsync());
        // Webhook PAYMENT.CAPTURE.REFUNDED: đơn 2 ⇒ refunded, gói vẫn Active.
        (await InScope(host, (s, _) => s.TrySetStatusAsync(codes[1].Id, PaymentOrder.Statuses.Refunded, [PaymentOrder.Statuses.Paid], default, DateTime.UtcNow)))
            .Should().BeTrue();
        var listed = await Json(await m.GetAsync($"{Base}/orders?q={codes[1].Code}"));
        listed.GetProperty("items")[0].GetProperty("premiumActive").GetBoolean().Should().BeTrue();

        (await m.PostAsJsonAsync($"{Base}/orders/{codes[1].Code}/refunded", new { note = "PayPal đã hoàn", revokePremium = false }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await m.PostAsJsonAsync($"{Base}/orders/{codes[1].Code}/refunded", new { note = "PayPal đã hoàn", revokePremium = true }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var after = await Db(db => db.PremiumSubscriptions.AsNoTracking().Where(s => s.TravelerId == t.Id).ToDictionaryAsync(s => s.Id));
        after[subs[0].Id].ExpiresAt.Should().Be(subs[0].ExpiresAt);
        after[subs[1].Id].Status.Should().Be(SubscriptionStatus.Cancelled);
        after[subs[2].Id].Status.Should().Be(SubscriptionStatus.Active);
        after[subs[2].Id].StartedAt.Should().Be(subs[0].ExpiresAt);
        after[subs[2].Id].ExpiresAt.Should().Be(subs[1].ExpiresAt);
        (await InScope(host, (s, _) => s.OnlinePremiumUntilAsync(t.Id, default))).Should().Be(subs[1].ExpiresAt);
        (await Json(await m.GetAsync($"{Base}/orders?q={codes[1].Code}"))).GetProperty("items")[0].GetProperty("premiumActive").GetBoolean().Should().BeFalse();
        (await m.PostAsJsonAsync($"{Base}/orders/{codes[1].Code}/refunded", new { note = "lần 2", revokePremium = true }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task RefundQuote_UnusedDays_RoundedDown_Within14()
    {
        using var host = Host();
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Manager);
        var usd = await PaidOrderAsync(host, "paypal");
        var vnd = await PaidOrderAsync(host, "sepay");
        Task SetPaidAgo(Guid id, double days) => Db(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE payment_orders SET paid_at = now() - make_interval(secs => {days * 86400}) WHERE id = {id}"));

        await SetPaidAgo(usd.Id, 2.5);
        await SetPaidAgo(vnd.Id, 2.5);
        var q1 = await Json(await m.GetAsync($"{Base}/orders/{usd.Code}/refund-quote"));
        q1.GetProperty("daysUsed").GetInt32().Should().Be(3);
        q1.GetProperty("amountMinor").GetInt32().Should().Be(449); // floor(499 × 27/30)
        q1.GetProperty("currency").GetString().Should().Be("USD");
        q1.GetProperty("within14Days").GetBoolean().Should().BeTrue();
        (await Json(await m.GetAsync($"{Base}/orders/{vnd.Code}/refund-quote"))).GetProperty("amountMinor").GetInt32().Should().Be(90000);

        await SetPaidAgo(vnd.Id, 14.5);
        var q3 = await Json(await m.GetAsync($"{Base}/orders/{vnd.Code}/refund-quote"));
        q3.GetProperty("daysUsed").GetInt32().Should().Be(15);
        q3.GetProperty("within14Days").GetBoolean().Should().BeFalse();
        q3.GetProperty("amountMinor").GetInt32().Should().Be(50000);

        // Kích hoạt tay đơn chuyển thiếu (60.000 đ) ⇒ hoàn theo số đã trả, không theo giá.
        await Db(db => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE payment_orders SET paid_amount_minor = 60000 WHERE id = {vnd.Id}"));
        (await Json(await m.GetAsync($"{Base}/orders/{vnd.Code}/refund-quote"))).GetProperty("amountMinor").GetInt32().Should().Be(30000);
    }

    [Fact]
    public async Task Orders_Search_ByEmail_And_Code_Events_Open_Resolve()
    {
        using var host = Host();
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Manager);
        var order = await OrderAsync(host, "sepay");
        var email = await Db(db => db.PassportAccounts.Where(a => a.Id == order.AccountId).Select(a => a.Email).SingleAsync());

        var byEmail = await Json(await m.GetAsync($"{Base}/orders?q={Uri.EscapeDataString(email[..20].ToUpperInvariant())}"));
        byEmail.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("code").GetString()).Should().Contain(order.Code);
        var byCode = await Json(await m.GetAsync($"{Base}/orders?q={order.Code.ToLowerInvariant()}"));
        byCode.GetProperty("total").GetInt32().Should().Be(1);
        byCode.GetProperty("items")[0].GetProperty("email").GetString().Should().Be(email);
        (await m.GetAsync($"{Base}/orders?status=weird")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var ev = await EventAsync("unmatched", 123000, "noi dung khach ghi");
        var open = await Json(await m.GetAsync($"{Base}/events?status=open&pageSize=100"));
        var row = open.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetGuid() == ev.Id);
        row.GetProperty("content").GetString().Should().Be("noi dung khach ghi");
        row.GetProperty("amountMinor").GetInt32().Should().Be(123000);

        (await m.PostAsJsonAsync($"{Base}/events/{ev.Id}/resolve", new { note = "" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await m.PostAsJsonAsync($"{Base}/events/{ev.Id}/resolve", new { note = "Đã hoàn lại cho khách" })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await AuditCountAsync("payment.resolve_event", ev.Id.ToString())).Should().Be(1);
        var openAfter = await Json(await m.GetAsync($"{Base}/events?status=open&pageSize=100"));
        openAfter.GetProperty("items").EnumerateArray().Should().NotContain(i => i.GetProperty("id").GetGuid() == ev.Id);
        var all = await Json(await m.GetAsync($"{Base}/events?status=all&pageSize=100"));
        all.GetProperty("items").EnumerateArray().Should().Contain(i => i.GetProperty("id").GetGuid() == ev.Id);
    }

    [Fact]
    public async Task Overview_MonthRevenue_PaidOnly_UsdVndSeparate()
    {
        using var host = Host();
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Manager);
        async Task<(long Usd, long Vnd)> Revenue()
        {
            var o = await Json(await m.GetAsync("/api/v1/admin/reports/overview"));
            return (o.GetProperty("paymentsMonthUsdCents").GetInt64(), o.GetProperty("paymentsMonthVnd").GetInt64());
        }

        var before = await Revenue();
        await PaidOrderAsync(host, "paypal");
        await PaidOrderAsync(host, "sepay");
        var refunded = await PaidOrderAsync(host, "sepay");
        (await InScope(host, (s, _) => s.MarkRefundedAsync(refunded, "test", false, default))).Should().BeTrue();
        var after = await Revenue();

        (after.Usd - before.Usd).Should().Be(499);
        (after.Vnd - before.Vnd).Should().Be(100000);
    }
}
