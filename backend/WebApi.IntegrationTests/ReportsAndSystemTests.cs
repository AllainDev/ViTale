using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Entities;
using Domain.Enums;

namespace WebApi.IntegrationTests;

/// <summary>V17: thống kê (Manager) + sức khoẻ / nhật ký lỗi (Admin). DB dùng chung ⇒ đo theo chênh lệch trước/sau.</summary>
[Collection("api")]
public class ReportsAndSystemTests
{
    private readonly ViTaleApiFactory _factory;
    public ReportsAndSystemTests(ViTaleApiFactory factory) => _factory = factory;

    private static async Task<JsonElement> Json(HttpResponseMessage r)
    {
        var body = await r.Content.ReadAsStringAsync();
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    [Fact]
    public async Task Overview_CountsClaimsInRange()
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var before = (await Json(await c.GetAsync("/api/v1/admin/reports/overview"))).GetProperty("tokens");

        await _factory.WithDbAsync(async db =>
        {
            var doll = Product.Create($"Rpt {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
            db.Products.Add(doll);
            var tr = Traveler.CreateAnonymous($"rpt-{Guid.NewGuid():N}");
            db.Travelers.Add(tr);
            var tokens = Enumerable.Range(0, 3).Select(i => new DollToken(doll.Id, $"VID-RPT-{Guid.NewGuid():N}", DateTime.UtcNow.AddYears(1))).ToList();
            tokens[0].Claim(tr.Id);
            tokens[1].Claim(tr.Id);
            db.DollTokens.AddRange(tokens);
            await db.SaveChangesAsync();
            return 0;
        });

        var after = await Json(await c.GetAsync("/api/v1/admin/reports/overview"));
        var t = after.GetProperty("tokens");
        Assert.Equal(3, t.GetProperty("generated").GetInt32() - before.GetProperty("generated").GetInt32());
        Assert.Equal(2, t.GetProperty("claimed").GetInt32() - before.GetProperty("claimed").GetInt32());
        Assert.Equal(30, after.GetProperty("claimsByDay").GetArrayLength());
        Assert.True(after.GetProperty("claimsByDay").EnumerateArray().Sum(d => d.GetProperty("count").GetInt32()) >= 2);
    }

    [Fact]
    public async Task Overview_FillsEmptyDays()
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var j = await Json(await c.GetAsync("/api/v1/admin/reports/overview?from=2020-01-01&to=2020-01-07"));
        Assert.Equal(7, j.GetProperty("claimsByDay").GetArrayLength());
        Assert.Equal(7, j.GetProperty("checkins").GetProperty("byDay").GetArrayLength());
        Assert.Equal(0d, j.GetProperty("tokens").GetProperty("claimRate").GetDouble());
    }

    [Fact]
    public async Task Events_UnknownName400_ValidCountsInFunnel()
    {
        var anon = _factory.CreateClient();
        var bad = await anon.PostAsync("/api/v1/events", new StringContent("{\"name\":\"hack\",\"sessionId\":\"s\"}"));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var sid = $"it-{Guid.NewGuid():N}";
        var ok = await anon.PostAsync("/api/v1/events", new StringContent(
            $"{{\"name\":\"checkin_attempt\",\"sessionId\":\"{sid}\",\"lang\":\"vi\",\"props\":{{\"result\":\"rejected\",\"reason\":\"TOO_FAR\",\"note\":\"drop me\"}}}}"));
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);

        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var j = await Json(await c.GetAsync("/api/v1/admin/reports/insights"));
        var ck = j.GetProperty("checkins");
        Assert.True(ck.GetProperty("rejected").GetInt32() >= 1);
        Assert.Contains(ck.GetProperty("reasons").EnumerateArray(), r => r.GetProperty("reason").GetString() == "TOO_FAR");
        Assert.Equal(5, j.GetProperty("funnel").GetArrayLength());
        Assert.Equal(30, j.GetProperty("chat").GetProperty("byDay").GetArrayLength());
        var props = await _factory.WithDbAsync(db => Task.FromResult(db.AnalyticsEvents.Single(e => e.SessionId == sid).Props));
        Assert.DoesNotContain("note", props);

        await anon.PostAsync("/api/v1/events", new StringContent($"{{\"name\":\"chat_message\",\"sessionId\":\"{sid}\",\"props\":{{\"mode\":\"premium\"}}}}"));
        var j2 = await Json(await c.GetAsync("/api/v1/admin/reports/insights"));
        Assert.True(j2.GetProperty("chat").GetProperty("byDay").EnumerateArray().Sum(d => d.GetProperty("premium").GetInt32()) >= 1);
    }

    [Fact]
    public async Task Insights_AudienceIgnoresPageViewEvents()
    {
        // Khoảng ngày riêng trong quá khứ (2021-03-05 giờ VN = 2021-03-04 17:00Z .. 03-05 17:00Z) để cô lập khỏi test khác.
        var at = new DateTime(2021, 3, 5, 3, 0, 0, DateTimeKind.Utc);
        var pv = $"it-pv-{Guid.NewGuid():N}";
        var go = $"it-go-{Guid.NewGuid():N}";
        await _factory.WithDbAsync(async db =>
        {
            db.AnalyticsEvents.Add(AnalyticsEvent.TryCreate("page_view", pv, null, "vi", "VN", null, at)!);
            db.AnalyticsEvents.Add(AnalyticsEvent.TryCreate("guide_open", go, null, "vi", "VN", null, at)!);
            await db.SaveChangesAsync();
            return 0;
        });

        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var j = await Json(await c.GetAsync("/api/v1/admin/reports/insights?from=2021-03-05&to=2021-03-05"));
        Assert.Equal(1, j.GetProperty("audience").GetProperty("sessions").GetInt32());
    }

    [Theory]
    [InlineData("from=2026-02-10&to=2026-02-01")]
    [InlineData("from=2024-01-01&to=2026-01-01")]
    public async Task Overview_InvalidRange_400(string qs)
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var r = await c.GetAsync("/api/v1/admin/reports/overview?" + qs);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Theory]
    [InlineData("claims")]
    [InlineData("requests")]
    [InlineData("checkins")]
    public async Task ExportCsv_Works(string dataset)
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var r = await c.GetAsync("/api/v1/admin/reports/export.csv?dataset=" + dataset);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("text/csv", r.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Errors_FindByShortCode()
    {
        var hex = Guid.NewGuid().ToString("N");
        await _factory.WithDbAsync(async db =>
        {
            db.AppErrorLogs.Add(AppErrorLog.Create($"00-{hex}-0123456789abcdef-01", "server", "Error", "boom", stack: "at X.Y()"));
            await db.SaveChangesAsync();
            return 0;
        });
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var j = await Json(await c.GetAsync("/api/v1/admin/system/errors?traceId=" + hex[..8].ToUpperInvariant()));
        var items = j.GetProperty("items");
        Assert.Equal(1, items.GetArrayLength());
        Assert.False(items[0].TryGetProperty("stack", out _));

        var id = items[0].GetProperty("id").GetString();
        var d = await Json(await c.GetAsync($"/api/v1/admin/system/errors/{id}"));
        Assert.Equal("at X.Y()", d.GetProperty("stack").GetString());
    }

    [Fact]
    public async Task Health_NoSecretsInBody()
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var r = await c.GetAsync("/api/v1/admin/system/health");
        var body = await r.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        foreach (var name in new[] { "STAFF_SECRET_KEY", "JWT_SECRET", "MINIMAX_API_KEY", "SMTP_PASSWORD", "DOLL_TOKEN_HMAC_SECRET" })
        {
            var v = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrEmpty(v) && v.Length >= 6) Assert.DoesNotContain(v, body);
        }
    }

    [Theory]
    [InlineData("/api/v1/admin/system/health")]
    [InlineData("/api/v1/admin/system/errors")]
    [InlineData("/api/v1/admin/system/audit")]
    public async Task Manager_CannotSeeSystem(string url)
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/admin/reports/overview")]
    [InlineData("/api/v1/admin/reports/export.csv?dataset=claims")]
    public async Task Admin_CannotSeeReports(string url)
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(url)).StatusCode);
    }
}
