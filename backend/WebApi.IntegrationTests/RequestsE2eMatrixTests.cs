using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.IntegrationTests;

/// <summary>
/// V3-20: ma trận phiếu yêu cầu end-to-end (docs/v3/TASK-V3-20). Dòng đã có ở <see cref="RequestsTests"/>
/// (Order, honeypot, rate limit 429, chuyển trạng thái sai 409, Manager/Admin thấy đúng hàng đợi, email mã hoá HTML) không lặp lại ở đây.
/// </summary>
[Collection("api")]
public class RequestsE2eMatrixTests
{
    private readonly ViTaleApiFactory _factory;
    public RequestsE2eMatrixTests(ViTaleApiFactory factory) => _factory = factory;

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
        var host = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IEmailService>();
            s.AddSingleton<IEmailService>(sp => new CapturingEmail(sp.GetRequiredService<IConfiguration>(), failSmtp));
        }));
        _ = host.CreateClient();
        return (host, (CapturingEmail)host.Services.GetRequiredService<IEmailService>());
    }

    private static object Body(string type, string email, string language = "en", string message = "Hello, I have a question about your dolls.",
        string? productSlug = null, string? accountEmail = null) => new
    {
        type, name = "Matrix Tester", email, contactChannel = "email", language, message, productSlug, accountEmail, website = "",
    };

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    private Task<CustomerRequest> Saved(string code) => _factory.WithDbAsync(db => db.CustomerRequests.SingleAsync(r => r.Code == code));

    private static async Task<List<Guid>> Ids(HttpClient c, string qs) =>
        (await Json(await c.GetAsync("/api/v1/admin/requests?pageSize=100&" + qs))).GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("id").GetGuid()).ToList();

    // #1 — 3 loại còn lại (Order ở RequestsTests): đúng loại, trường riêng, email đúng ngôn ngữ, đúng hàng đợi.
    [Fact]
    public async Task M1_ThreeTypes_SavedWithTypeFields_LanguageEmail_AndQueue()
    {
        var (host, email) = NewHost();
        var client = host.CreateClient();
        var tag = Guid.NewGuid().ToString("N")[..8];

        var q = await client.PostAsJsonAsync("/api/v1/requests", Body("ProductQuestion", $"pq-{tag}@example.com", "vi", "Búp bê này có giặt được không ạ?"));
        var a = await client.PostAsJsonAsync("/api/v1/requests", Body("AccountSupport", $"as-{tag}@example.com", accountEmail: $"Login-{tag}@Example.com"));
        var o = await client.PostAsJsonAsync("/api/v1/requests", Body("Other", $"ot-{tag}@example.com"));
        foreach (var r in new[] { q, a, o }) r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());

        var codes = new List<string>();
        foreach (var r in new[] { q, a, o }) codes.Add((await Json(r)).GetProperty("code").GetString()!);
        codes.Should().OnlyContain(c => System.Text.RegularExpressions.Regex.IsMatch(c, "^VT-[0-9A-HJKMNP-TV-Z]{6}$"));

        var pq = await Saved(codes[0]); var asr = await Saved(codes[1]); var ot = await Saved(codes[2]);
        pq.Type.Should().Be(RequestType.ProductQuestion);
        asr.Type.Should().Be(RequestType.AccountSupport);
        asr.AccountEmail.Should().Be($"login-{tag}@example.com");
        ot.Type.Should().Be(RequestType.Other);
        ot.AccountEmail.Should().BeNull();
        ot.Quantity.Should().BeNull();

        email.Sent.Should().Contain(m => m.To == $"pq-{tag}@example.com" && m.Subject == $"ViTale đã nhận yêu cầu {codes[0]}");
        email.Sent.Should().Contain(m => m.To == $"as-{tag}@example.com" && m.Subject == $"We've received your request {codes[1]}");

        var (manager, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var mIds = await Ids(manager, "search=" + tag);
        var aIds = await Ids(admin, "search=" + tag);
        mIds.Should().BeEquivalentTo([pq.Id, ot.Id]);
        aIds.Should().BeEquivalentTo([asr.Id]);
    }

    // #2 — khách đã đăng nhập gửi ⇒ gắn traveler, hiện ở "Phiếu của tôi".
    [Fact]
    public async Task M2_LoggedInSender_LinkedAndListedInMyRequests()
    {
        var (host, _) = NewHost();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var accEmail = $"itest-req-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(accEmail, auth.HashPassword("IntegrationTest123!"), "Req Tester");
        account.MarkEmailVerified();
        db.PassportAccounts.Add(account);
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.Travelers.Add(traveler);
        await db.SaveChangesAsync();

        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GenerateJwt(traveler.Id, accEmail, true));
        // Gửi bằng email KHÁC email tài khoản ⇒ vẫn phải hiện nhờ traveler_id.
        var res = await client.PostAsJsonAsync("/api/v1/requests", Body("Other", $"other-{Guid.NewGuid():N}@example.com"));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var code = (await Json(res)).GetProperty("code").GetString()!;

        (await Saved(code)).TravelerId.Should().Be(traveler.Id);
        var mine = await Json(await client.GetAsync("/api/v1/me/requests"));
        mine.EnumerateArray().Select(e => e.GetProperty("code").GetString()).Should().Contain(code);

        // #5 (phía khách): người khác không thấy phiếu này ở "Phiếu của tôi".
        var (stranger, _, _) = await RegisteredStrangerAsync(host);
        (await Json(await stranger.GetAsync("/api/v1/me/requests"))).EnumerateArray()
            .Select(e => e.GetProperty("code").GetString()).Should().NotContain(code);
    }

    private static async Task<(HttpClient, Guid, string)> RegisteredStrangerAsync(WebApplicationFactory<Program> host)
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var email = $"itest-stranger-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Stranger");
        account.MarkEmailVerified();
        db.PassportAccounts.Add(account);
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.Travelers.Add(traveler);
        await db.SaveChangesAsync();
        var c = host.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GenerateJwt(traveler.Id, email, true));
        return (c, traveler.Id, email);
    }

    // #3 — lọc loại / trạng thái / ngày, tìm theo email và mã, phân trang.
    [Fact]
    public async Task M3_ManagerList_FiltersSearchAndPaging()
    {
        var (host, _) = NewHost();
        var client = host.CreateClient();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var codes = new List<string>();
        for (var i = 0; i < 3; i++)
        {
            var r = await client.PostAsJsonAsync("/api/v1/requests", Body(i == 0 ? "ProductQuestion" : "Other", $"f{i}-{tag}@example.com"));
            codes.Add((await Json(r)).GetProperty("code").GetString()!);
        }
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        (await Ids(m, $"search={tag}")).Should().HaveCount(3);
        (await Ids(m, $"search={tag}&type=ProductQuestion")).Should().HaveCount(1);
        (await Ids(m, $"search=f1-{tag}@example.com")).Should().HaveCount(1);
        (await Ids(m, $"search={codes[2]}")).Should().ContainSingle();
        (await Ids(m, $"search={tag}&status=Contacted")).Should().BeEmpty();

        var todayVn = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        (await Ids(m, $"search={tag}&from={todayVn:yyyy-MM-dd}&to={todayVn:yyyy-MM-dd}")).Should().HaveCount(3);
        (await Ids(m, $"search={tag}&to={todayVn.AddDays(-1):yyyy-MM-dd}")).Should().BeEmpty();

        var page = await Json(await m.GetAsync($"/api/v1/admin/requests?search={tag}&pageSize=2&page=2"));
        page.GetProperty("total").GetInt32().Should().Be(3);
        page.GetProperty("items").GetArrayLength().Should().Be(1);
    }

    // #4 — nhận, đổi trạng thái theo luồng, ghi chú, lịch sử có ai/khi nào.
    [Fact]
    public async Task M4_Flow_History_HasWhoAndWhen()
    {
        var (host, _) = NewHost();
        var code = (await Json(await host.CreateClient().PostAsJsonAsync("/api/v1/requests", Body("Other", $"h-{Guid.NewGuid():N}@example.com")))).GetProperty("code").GetString()!;
        var id = (await Saved(code)).Id;
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        async Task<string> NextAsync() => (await Json(await m.GetAsync($"/api/v1/admin/requests/{id}"))).GetProperty("allowedNextStatuses")
            .EnumerateArray().Select(x => x.GetString()!).First(x => x != "Cancelled");
        (await m.PostAsJsonAsync($"/api/v1/admin/requests/{id}/status", new { status = await NextAsync() })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await m.PostAsJsonAsync($"/api/v1/admin/requests/{id}/notes", new { body = "Khách hẹn gọi lại chiều" })).StatusCode.Should().Be(HttpStatusCode.OK);
        var allowed = (await Json(await m.GetAsync($"/api/v1/admin/requests/{id}"))).GetProperty("allowedNextStatuses")
            .EnumerateArray().Select(x => x.GetString()!).ToList();
        allowed.Should().NotBeEmpty();
        (await m.PostAsJsonAsync($"/api/v1/admin/requests/{id}/status", new { status = allowed[0] })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await m.PostAsJsonAsync($"/api/v1/admin/requests/{id}/status", new { status = "New" })).StatusCode.Should().Be(HttpStatusCode.Conflict);

        var events = (await Json(await m.GetAsync($"/api/v1/admin/requests/{id}"))).GetProperty("events").EnumerateArray().ToList();
        events.Select(e => e.GetProperty("kind").GetString()).Should().Contain(["created", "assigned", "status", "note"]);
        events.Where(e => e.GetProperty("kind").GetString() is "status" or "note" or "assigned")
            .Should().OnlyContain(e => !string.IsNullOrEmpty(e.GetProperty("staffName").GetString()) && e.GetProperty("createdAt").GetDateTime() > DateTime.UtcNow.AddMinutes(-5));
    }

    // #5 — Admin không thấy Order (404 theo id).
    [Fact]
    public async Task M5_Admin_GetOrderById_404()
    {
        var order = await _factory.WithDbAsync(async db =>
        {
            var p = Product.Create($"Doll {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
            db.Products.Add(p);
            var r = CustomerRequest.Create("VT-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(), RequestType.Order, "Seed", "seed@example.com",
                null, "email", "vi", "Cho mình đặt 1 bé nhé.", p.Id, 1, "Hà Nội, Việt Nam", null, null, null, DateOnly.FromDateTime(DateTime.UtcNow));
            db.CustomerRequests.Add(r);
            await db.SaveChangesAsync();
            return r.Id;
        });
        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        (await admin.GetAsync($"/api/v1/admin/requests/{order}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await admin.PostAsJsonAsync($"/api/v1/admin/requests/{order}/status", new { status = "Contacted" })).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // #6 — dữ liệu độc lưu nguyên văn (UI hiện dạng chữ — e2e), quá dài ⇒ 400.
    [Fact]
    public async Task M6_HostileInput_StoredVerbatim_TooLong400()
    {
        var (host, _) = NewHost();
        var client = host.CreateClient();
        const string xss = "<img src=x onerror=alert(1)> please check";
        var res = await client.PostAsJsonAsync("/api/v1/requests", Body("Other", $"x-{Guid.NewGuid():N}@example.com", message: xss));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await Saved((await Json(res)).GetProperty("code").GetString()!)).Id;
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        (await Json(await m.GetAsync($"/api/v1/admin/requests/{id}"))).GetProperty("message").GetString().Should().Be(xss);

        var tooLong = await client.PostAsJsonAsync("/api/v1/requests", Body("Other", "long@example.com", message: new string('a', 4001)));
        tooLong.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Json(tooLong)).GetProperty("details").GetProperty("field").GetString().Should().Be("message");
    }

    // #8 — SMTP lỗi: phiếu vẫn lưu, khách vẫn 201, có dòng app_error_logs.
    [Fact]
    public async Task M8_SmtpDown_RequestSaved_ErrorLogged()
    {
        var (host, _) = NewHost(failSmtp: true);
        var res = await host.CreateClient().PostAsJsonAsync("/api/v1/requests", Body("Other", $"smtp-{Guid.NewGuid():N}@example.com"));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var code = (await Json(res)).GetProperty("code").GetString()!;
        (await Saved(code)).Status.Should().Be(RequestStatus.New);
        var logged = await _factory.WithDbAsync(db => db.AppErrorLogs.AnyAsync(l => l.ErrorCode == "REQUEST_EMAIL_FAILED" && l.Message!.Contains(code)));
        logged.Should().BeTrue();
    }

    // #9 — phiếu > 24 h chưa ai nhận ⇒ dashboard (V3-19) liệt kê quá hạn.
    [Fact]
    public async Task M9_Unhandled24h_ShowsAsOverdueOnDashboard()
    {
        var (host, _) = NewHost();
        var code = (await Json(await host.CreateClient().PostAsJsonAsync("/api/v1/requests", Body("Other", $"od-{Guid.NewGuid():N}@example.com")))).GetProperty("code").GetString()!;
        await _factory.WithDbAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE customer_requests SET created_at = now() - interval '30 hours' WHERE code = {code}"));
        var (m, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var overdue = (await Json(await m.GetAsync("/api/v1/admin/reports/insights"))).GetProperty("requests").GetProperty("overdue");
        overdue.EnumerateArray().Should().Contain(r => r.GetProperty("code").GetString() == code && r.GetProperty("hoursWaiting").GetDouble() >= 29);
    }
}
