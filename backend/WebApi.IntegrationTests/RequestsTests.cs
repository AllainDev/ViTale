using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Constants;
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

/// <summary>V13: phiếu yêu cầu — form công khai, hàng đợi theo role, luồng trạng thái, email.</summary>
[Collection("api")]
public class RequestsTests
{
    private readonly ViTaleApiFactory _factory;
    public RequestsTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>SMTP thật bị thay bằng bản bắt thư — vẫn dựng nội dung từ template thật.</summary>
    private sealed class CapturingEmail(IConfiguration cfg) : SmtpEmailService(cfg, NullLogger<SmtpEmailService>.Instance)
    {
        public ConcurrentQueue<(string To, string Subject, string Body)> Sent { get; } = new();

        protected override Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
        {
            Sent.Enqueue((toEmail, subject, htmlBody));
            return Task.FromResult(true);
        }
    }

    /// <summary>Host con: thư giả + rate limiter riêng (mỗi host một limiter ⇒ các test POST không ăn hạn mức của nhau).</summary>
    private (WebApplicationFactory<Program> Host, CapturingEmail Email) NewHost()
    {
        CapturingEmail? email = null;
        var host = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IEmailService>();
            s.AddSingleton<IEmailService>(sp => email ??= new CapturingEmail(sp.GetRequiredService<IConfiguration>()));
        }));
        _ = host.CreateClient();
        email = (CapturingEmail)host.Services.GetRequiredService<IEmailService>();
        return (host, email);
    }

    private async Task<string> SeedDollSlugAsync()
    {
        _ = _factory.CreateClient();
        return await _factory.WithDbAsync(async db =>
        {
            var slug = $"req-doll-{Guid.NewGuid():N}"[..20];
            var p = Product.Create($"Doll {slug}", "Huế", ProductType.Doll);
            p.UpdateDetails(slug: slug);
            db.Products.Add(p);
            await db.SaveChangesAsync();
            return slug;
        });
    }

    private static object OrderBody(string slug, object? quantity = null, string message = "I'd like two dolls for my nieces, please.") => new
    {
        type = "Order", name = "Anna", email = "Anna@Example.com", phone = "+44 7700 900123", contactChannel = "whatsapp",
        language = "en", message, productSlug = slug, quantity = quantity ?? 2, deliveryPlace = "Hotel X, Hoan Kiem, Hanoi",
        desiredDate = (string?)null, accountEmail = (string?)null, website = "",
    };

    private async Task<Guid> SeedRequestAsync(RequestType type)
    {
        _ = _factory.CreateClient();
        return await _factory.WithDbAsync(async db =>
        {
            Guid? productId = null;
            if (type == RequestType.Order)
            {
                var p = Product.Create($"Doll {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
                db.Products.Add(p);
                productId = p.Id;
            }
            var r = CustomerRequest.Create("VT-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(), type, "Seed", "seed@example.com",
                null, "email", "vi", "Cần hỗ trợ giúp mình với.", productId,
                type == RequestType.Order ? 1 : null, type == RequestType.Order ? "Hà Nội, Việt Nam" : null, null,
                type == RequestType.AccountSupport ? "seed@example.com" : null, null, DateOnly.FromDateTime(DateTime.UtcNow));
            db.CustomerRequests.Add(r);
            await db.SaveChangesAsync();
            return r.Id;
        });
    }

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Create_Order_Ok()
    {
        var slug = await SeedDollSlugAsync();
        var (host, email) = NewHost();
        var client = host.CreateClient();

        var res = await client.PostAsJsonAsync("/api/v1/requests", OrderBody(slug));

        res.StatusCode.Should().Be(HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        var code = (await Json(res)).GetProperty("code").GetString()!;
        code.Should().MatchRegex("^VT-[0-9A-HJKMNP-TV-Z]{6}$");

        var saved = await _factory.WithDbAsync(async db =>
        {
            var r = await db.CustomerRequests.SingleAsync(x => x.Code == code);
            var kinds = await db.CustomerRequestEvents.Where(e => e.RequestId == r.Id).Select(e => e.Kind).ToListAsync();
            return new { r.Email, r.Status, r.Quantity, kinds };
        });
        saved.Email.Should().Be("anna@example.com");
        saved.Status.Should().Be(RequestStatus.New);
        saved.Quantity.Should().Be(2);
        saved.kinds.Should().Contain(["created", "email"]);

        email.Sent.Should().HaveCount(2);
        email.Sent.Should().Contain(m => m.To == "anna@example.com" && m.Subject == $"We've received your request {code}");
        email.Sent.Should().Contain(m => m.Subject.StartsWith($"[ViTale] Phiếu mới {code}"));
    }

    [Fact]
    public async Task Create_Order_MissingQuantity_Returns400_WithField()
    {
        var slug = await SeedDollSlugAsync();
        var (host, _) = NewHost();
        var body = new
        {
            type = "order", name = "Anna", email = "anna@example.com", contactChannel = "email", language = "en",
            message = "I'd like two dolls please.", productSlug = slug, deliveryPlace = "Hotel X, Hanoi", website = "",
        };

        var res = await host.CreateClient().PostAsJsonAsync("/api/v1/requests", body);

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await Json(res);
        json.GetProperty("errorCode").GetString().Should().Be("VALIDATION_ERROR");
        json.GetProperty("details").GetProperty("field").GetString().Should().Be("quantity");
    }

    [Fact]
    public async Task Honeypot_Returns201_ButSavesNothing()
    {
        var (host, email) = NewHost();
        var body = new { type = "Other", name = "Bot", email = "bot@example.com", contactChannel = "email", language = "en", message = "Buy cheap stuff now!!!", website = "http://spam" };

        var res = await host.CreateClient().PostAsJsonAsync("/api/v1/requests", body);

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var code = (await Json(res)).GetProperty("code").GetString();
        (await _factory.WithDbAsync(db => db.CustomerRequests.AnyAsync(r => r.Code == code || r.Email == "bot@example.com")))
            .Should().BeFalse();
        email.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task EmailBody_IsHtmlEncoded()
    {
        var slug = await SeedDollSlugAsync();
        var (host, email) = NewHost();

        var res = await host.CreateClient().PostAsJsonAsync("/api/v1/requests", OrderBody(slug, message: "<script>alert(1)</script> hello there"));

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        email.Sent.Should().NotBeEmpty();
        email.Sent.Should().OnlyContain(m => !m.Body.Contains("<script>"));
        email.Sent.Should().Contain(m => m.Body.Contains("&lt;script&gt;"));
    }

    [Fact]
    [Trait("slow", "true")]
    public async Task RateLimit_SixthRequestWithinTenMinutes_Returns429()
    {
        var (host, _) = NewHost();
        var client = host.CreateClient();
        var body = new { type = "Other", name = "Anna", email = "anna@example.com", contactChannel = "email", language = "en", message = "Just a question about shipping.", website = "" };

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++) statuses.Add((await client.PostAsJsonAsync("/api/v1/requests", body)).StatusCode);

        statuses.Take(5).Should().OnlyContain(s => s == HttpStatusCode.Created);
        statuses[5].Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Manager_DoesNotSeeAccountSupport()
    {
        var support = await SeedRequestAsync(RequestType.AccountSupport);
        var order = await SeedRequestAsync(RequestType.Order);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var list = await Json(await client.GetAsync("/api/v1/admin/requests?pageSize=100"));
        var ids = list.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToList();

        ids.Should().Contain(order).And.NotContain(support);
        list.GetProperty("items").EnumerateArray().Should().OnlyContain(i => i.GetProperty("type").GetString() != "AccountSupport");
        (await Json(await client.GetAsync("/api/v1/admin/requests?type=AccountSupport"))).GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task Admin_SeesOnlyAccountSupport()
    {
        var support = await SeedRequestAsync(RequestType.AccountSupport);
        await SeedRequestAsync(RequestType.Other);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var list = await Json(await client.GetAsync("/api/v1/admin/requests?pageSize=100"));

        list.GetProperty("items").EnumerateArray().Should().OnlyContain(i => i.GetProperty("type").GetString() == "AccountSupport");
        list.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).Should().Contain(support);
        list.GetProperty("counts").GetProperty("New").GetInt32().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Manager_GetAccountSupportById_404()
    {
        var support = await SeedRequestAsync(RequestType.AccountSupport);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var res = await client.GetAsync($"/api/v1/admin/requests/{support}");

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task InvalidTransition_409_WithAllowed()
    {
        var order = await SeedRequestAsync(RequestType.Order);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var res = await client.PostAsJsonAsync($"/api/v1/admin/requests/{order}/status", new { status = "Paid" });

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var json = await Json(res);
        json.GetProperty("errorCode").GetString().Should().Be("REQUEST_INVALID_TRANSITION");
        json.GetProperty("details").GetProperty("allowed").EnumerateArray().Select(a => a.GetString())
            .Should().BeEquivalentTo(["Contacted", "Cancelled"]);
    }

    [Fact]
    public async Task Status_AutoAssigns_AndAudits()
    {
        var order = await SeedRequestAsync(RequestType.Order);
        var (client, staffId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var res = await client.PostAsJsonAsync($"/api/v1/admin/requests/{order}/status", new { status = "Contacted", note = "Đã nhắn WhatsApp" });

        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var detail = await Json(res);
        detail.GetProperty("status").GetString().Should().Be("Contacted");
        detail.GetProperty("assigneeStaffId").GetGuid().Should().Be(staffId);
        detail.GetProperty("allowedNextStatuses").EnumerateArray().Select(a => a.GetString()).Should().BeEquivalentTo(["Confirmed", "Cancelled"]);
        detail.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("kind").GetString()).Should().Contain(["assigned", "status"]);

        var audited = await _factory.WithDbAsync(db => db.StaffAuditLogs.AnyAsync(a =>
            a.StaffId == staffId && a.Action == StaffAuditActions.RequestStatus && a.EntityId == order.ToString()));
        audited.Should().BeTrue();
    }

    [Fact]
    public async Task Assign_ToOtherRole_400()
    {
        var order = await SeedRequestAsync(RequestType.Order);
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var (_, adminId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var res = await client.PostAsJsonAsync($"/api/v1/admin/requests/{order}/assign", new { staffId = adminId });

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Json(res)).GetProperty("details").GetProperty("field").GetString().Should().Be("staffId");
    }

    [Fact]
    public async Task Note_IsRecorded_ButNotInAuditSummary()
    {
        var other = await SeedRequestAsync(RequestType.Other);
        var (client, staffId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var res = await client.PostAsJsonAsync($"/api/v1/admin/requests/{other}/notes", new { body = "bí mật nội bộ" });

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Json(res)).GetProperty("events").EnumerateArray().Should().Contain(e => e.GetProperty("body").GetString() == "bí mật nội bộ");
        var summaries = await _factory.WithDbAsync(db => db.StaffAuditLogs
            .Where(a => a.StaffId == staffId && a.Action == StaffAuditActions.RequestNote).Select(a => a.Summary).ToListAsync());
        summaries.Should().NotBeEmpty().And.OnlyContain(s => s == null || !s.Contains("bí mật"));
    }
}
