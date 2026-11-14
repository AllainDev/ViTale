using System.Net;
using System.Text.Json;
using Domain.Entities;
using Domain.Enums;

namespace WebApi.IntegrationTests;

/// <summary>Traffic: GET /admin/traffic gom page_view / chat theo giờ-ngày VN. DB dùng chung ⇒ mỗi test một khoảng ngày riêng trong quá khứ.</summary>
[Collection("api")]
public class TrafficReportTests
{
    private readonly ViTaleApiFactory _factory;
    public TrafficReportTests(ViTaleApiFactory factory) => _factory = factory;

    // AdjustToUniversal: không có cờ này Parse("...Z") đổi sang giờ máy (UTC+7) ⇒ seed lệch 7 giờ.
    private static DateTime Utc(string iso) =>
        DateTime.Parse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal);

    private static AnalyticsEvent Pv(string visitor, string at, string path = "/", string device = "mobile", string? country = "VN") =>
        AnalyticsEvent.TryCreate("page_view", "s-" + visitor, null, "vi", country,
            new Dictionary<string, string?> { ["path"] = path, ["device"] = device, ["os"] = "ios", ["browser"] = "safari", ["screen"] = "390x844" },
            Utc(at), visitor)!;

    private Task SeedAsync(params AnalyticsEvent[] events) => _factory.WithDbAsync(async db =>
    {
        db.AnalyticsEvents.AddRange(events);
        await db.SaveChangesAsync();
        return 0;
    });

    private async Task<JsonElement> GetAsync(string query)
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var r = await c.GetAsync("/api/v1/admin/traffic" + query);
        var body = await r.Content.ReadAsStringAsync();
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static int[] Values(JsonElement j, string series, string key) =>
        j.GetProperty(series).GetProperty("points").EnumerateArray().Select(p => p.GetProperty("values").GetProperty(key).GetInt32()).ToArray();

    private static string V() => "v-" + Guid.NewGuid().ToString("N");

    [Fact]
    public async Task Visitors_DistinctPerBucketAndTotal()
    {
        string a = V(), b = V();
        await SeedAsync(
            Pv(a, "2025-03-01T02:00:00Z"), Pv(a, "2025-03-01T03:00:00Z"), Pv(a, "2025-03-01T04:00:00Z"),
            Pv(a, "2025-03-02T02:00:00Z"), Pv(b, "2025-03-02T05:00:00Z"));

        var j = await GetAsync("?from=2025-03-01&to=2025-03-02");
        Assert.Equal("day", j.GetProperty("bucket").GetString());
        Assert.Equal(["visitors"], j.GetProperty("visitors").GetProperty("keys").EnumerateArray().Select(k => k.GetString()!).ToArray());
        Assert.Equal([1, 2], Values(j, "visitors", "visitors"));
        Assert.Equal([3, 2], Values(j, "pageViews", "views"));
        Assert.Equal(2, j.GetProperty("totals").GetProperty("visitors").GetInt32());
        Assert.Equal(5, j.GetProperty("totals").GetProperty("pageViews").GetInt32());
        Assert.Equal("2025-03-01T00:00:00", j.GetProperty("visitors").GetProperty("points")[0].GetProperty("at").GetString());
    }

    [Fact]
    public async Task VnDayBoundary()
    {
        await SeedAsync(Pv(V(), "2025-04-01T17:30:00Z"));
        var j = await GetAsync("?from=2025-04-01&to=2025-04-02");
        Assert.Equal([0, 1], Values(j, "pageViews", "views"));
    }

    [Fact]
    public async Task EmptyRange_ZeroFilled()
    {
        var j = await GetAsync("?from=2025-01-10&to=2025-01-16");
        Assert.Equal("day", j.GetProperty("bucket").GetString());
        string[] series = ["visitors", "pageViews", "pages", "newVsReturning", "devices", "os", "browsers", "countries", "chatByTier", "chatters", "limitHits", "newAccounts"];
        foreach (var s in series)
        {
            var keys = j.GetProperty(s).GetProperty("keys").EnumerateArray().Select(k => k.GetString()!).ToList();
            var points = j.GetProperty(s).GetProperty("points").EnumerateArray().ToList();
            Assert.True(points.Count == 7, $"{s}: {points.Count}");
            foreach (var p in points)
            {
                var values = p.GetProperty("values").EnumerateObject().ToList();
                Assert.Equal(keys, values.Select(v => v.Name).ToList());
                Assert.All(values, v => Assert.Equal(0, v.Value.GetInt32()));
            }
        }
        Assert.Equal(["mobile", "desktop", "tablet"], j.GetProperty("devices").GetProperty("keys").EnumerateArray().Select(k => k.GetString()!).ToArray());
        Assert.Equal(["guest", "member", "premium", "unknown"], j.GetProperty("chatByTier").GetProperty("keys").EnumerateArray().Select(k => k.GetString()!).ToArray());
        Assert.Equal(["guest", "member", "premium", "ip", "budget"], j.GetProperty("limitHits").GetProperty("keys").EnumerateArray().Select(k => k.GetString()!).ToArray());
        Assert.All(j.GetProperty("totals").EnumerateObject(), t => Assert.Equal(0, t.Value.GetInt32()));
        Assert.Equal(7, j.GetProperty("tokensByDay").GetArrayLength());
        Assert.Equal(4000000, j.GetProperty("dailyTokenBudget").GetInt64());
        Assert.Equal(["pages", "countries", "screens", "browsers", "os"], j.GetProperty("rankings").EnumerateObject().Select(p => p.Name).ToArray());
    }

    [Fact]
    public async Task TopKeysPlusOther()
    {
        var events = new List<AnalyticsEvent>();
        string[] paths = ["/a", "/b", "/c", "/d", "/e", "/f"];
        for (var i = 0; i < paths.Length; i++)
            for (var n = 0; n < 6 - i; n++)
                events.Add(Pv(V(), "2025-05-01T03:00:00Z", paths[i]));
        await SeedAsync(events.ToArray());

        var j = await GetAsync("?from=2025-05-01&to=2025-05-02");
        Assert.Equal(["/a", "/b", "/c", "/d", "other"], j.GetProperty("pages").GetProperty("keys").EnumerateArray().Select(k => k.GetString()!).ToArray());
        Assert.Equal([6, 0], Values(j, "pages", "/a"));
        Assert.Equal([3, 0], Values(j, "pages", "/d"));
        Assert.Equal([3, 0], Values(j, "pages", "other"));
        var ranking = j.GetProperty("rankings").GetProperty("pages").EnumerateArray().ToList();
        Assert.Equal(6, ranking.Count);
        Assert.Equal("/f", ranking[5].GetProperty("key").GetString());
        Assert.Equal(1, ranking[5].GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task DeviceFilter_AppliesToTrafficNotChat()
    {
        await SeedAsync(
            Pv(V(), "2025-06-01T03:00:00Z", device: "mobile"), Pv(V(), "2025-06-01T03:00:00Z", device: "mobile"),
            Pv(V(), "2025-06-01T03:00:00Z", device: "desktop"),
            AnalyticsEvent.CreateServer("chat_ask", Guid.NewGuid(), new Dictionary<string, string?> { ["tier"] = "guest" }, Utc("2025-06-01T04:00:00Z")),
            AnalyticsEvent.CreateServer("chat_ask", Guid.NewGuid(), new Dictionary<string, string?> { ["tier"] = "member" }, Utc("2025-06-01T04:00:00Z")));

        var all = await GetAsync("?from=2025-06-01&to=2025-06-02");
        var mobile = await GetAsync("?from=2025-06-01&to=2025-06-02&device=mobile");
        Assert.Equal([3, 0], Values(all, "pageViews", "views"));
        Assert.Equal([2, 0], Values(mobile, "pageViews", "views"));
        Assert.Equal([0, 0], Values(mobile, "devices", "desktop"));
        Assert.Equal([1, 0], Values(mobile, "chatByTier", "guest"));
        Assert.Equal([1, 0], Values(mobile, "chatByTier", "member"));
        Assert.Equal(2, mobile.GetProperty("totals").GetProperty("chatQuestions").GetInt32());
        Assert.Equal(2, mobile.GetProperty("totals").GetProperty("chatters").GetInt32());
    }

    [Fact]
    public async Task NewVsReturning()
    {
        string a = V(), b = V();
        await SeedAsync(Pv(a, "2025-07-01T03:00:00Z"), Pv(a, "2025-07-02T03:00:00Z"), Pv(b, "2025-07-02T04:00:00Z"));

        var j = await GetAsync("?from=2025-07-01&to=2025-07-02");
        Assert.Equal([1, 1], Values(j, "newVsReturning", "new"));
        Assert.Equal([0, 1], Values(j, "newVsReturning", "returning"));
    }

    [Fact]
    public async Task LimitHits_DistinctPeople()
    {
        var t = Guid.NewGuid();
        AnalyticsEvent Limit(string code, string at) =>
            AnalyticsEvent.CreateServer("chat_limit", t, new Dictionary<string, string?> { ["tier"] = "guest", ["code"] = code }, Utc(at));
        await SeedAsync(
            Limit("GUEST_LIMIT_REACHED", "2025-08-01T03:00:00Z"), Limit("GUEST_LIMIT_REACHED", "2025-08-01T04:00:00Z"),
            Limit("GUEST_LIMIT_REACHED", "2025-08-01T05:00:00Z"), Limit("CHAT_BUDGET_EXHAUSTED", "2025-08-01T06:00:00Z"));

        var j = await GetAsync("?from=2025-08-01&to=2025-08-02");
        Assert.Equal([1, 0], Values(j, "limitHits", "guest"));
        Assert.Equal([1, 0], Values(j, "limitHits", "budget"));
        Assert.Equal([0, 0], Values(j, "limitHits", "member"));
        Assert.Equal([0, 0], Values(j, "limitHits", "ip"));
    }

    [Fact]
    public async Task Range24h_Has24HourBuckets()
    {
        var j = await GetAsync("");
        Assert.Equal("hour", j.GetProperty("bucket").GetString());
        Assert.Equal(24, j.GetProperty("visitors").GetProperty("points").GetArrayLength());
        Assert.Equal(24, j.GetProperty("chatByTier").GetProperty("points").GetArrayLength());

        var day = await GetAsync("?from=2025-01-10&to=2025-01-10");
        Assert.Equal("hour", day.GetProperty("bucket").GetString());
        Assert.Equal(24, day.GetProperty("pageViews").GetProperty("points").GetArrayLength());

        var week = await GetAsync("?range=7d");
        Assert.Equal("day", week.GetProperty("bucket").GetString());
        Assert.Equal(7, week.GetProperty("pageViews").GetProperty("points").GetArrayLength());
    }

    [Fact]
    public async Task Auth()
    {
        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var (manager, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/v1/admin/traffic")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync("/api/v1/admin/traffic")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/traffic")).StatusCode);
    }

    [Fact]
    public async Task InvalidRange_400()
    {
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var r = await c.GetAsync("/api/v1/admin/traffic?from=2025-03-02&to=2025-03-01");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("VALIDATION_ERROR", await r.Content.ReadAsStringAsync());
    }
}
