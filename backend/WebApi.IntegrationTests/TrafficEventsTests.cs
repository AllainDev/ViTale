using System.Net;
using System.Text.Json;

namespace WebApi.IntegrationTests;

/// <summary>Traffic: /events nhận page_view + visitor id, thiết bị/HĐH/trình duyệt do server suy từ User-Agent.</summary>
[Collection("api")]
public class TrafficEventsTests
{
    private const string IPhoneUa = "Mozilla/5.0 (iPhone; CPU iPhone OS 17_4 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Mobile/15E148 Safari/604.1";
    private readonly ViTaleApiFactory _factory;
    public TrafficEventsTests(ViTaleApiFactory factory) => _factory = factory;

    private static HttpRequestMessage Post(string json, string? ua = null, string? country = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/events") { Content = new StringContent(json, System.Text.Encoding.UTF8, "text/plain") };
        if (ua != null) req.Headers.TryAddWithoutValidation("User-Agent", ua);
        if (country != null) req.Headers.TryAddWithoutValidation("X-Country", country);
        return req;
    }

    [Fact]
    public async Task PageView_StoresVisitorPathAndParsedUa()
    {
        var sid = "s-" + Guid.NewGuid().ToString("N");
        var vid = "v-" + Guid.NewGuid().ToString("N");
        var res = await _factory.CreateClient().SendAsync(Post(
            $"{{\"name\":\"page_view\",\"sessionId\":\"{sid}\",\"lang\":\"vi\",\"visitorId\":\"{vid}\",\"props\":{{\"path\":\"/discover\",\"screen\":\"390x844\",\"os\":\"windows\"}}}}",
            IPhoneUa, "VN"));
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);

        var e = await _factory.WithDbAsync(db => Task.FromResult(db.AnalyticsEvents.Single(x => x.SessionId == sid)));
        Assert.Equal(vid, e.VisitorId);
        Assert.Equal("VN", e.Country);
        var p = JsonSerializer.Deserialize<Dictionary<string, string>>(e.Props)!;
        Assert.Equal("/discover", p["path"]);
        Assert.Equal("390x844", p["screen"]);
        Assert.Equal("mobile", p["device"]);
        Assert.Equal("ios", p["os"]);
        Assert.Equal("safari", p["browser"]);
    }

    [Theory]
    [InlineData("chat_ask")]
    [InlineData("chat_limit")]
    public async Task ServerOnlyNames_Return400(string name)
    {
        var sid = "s-" + Guid.NewGuid().ToString("N");
        var res = await _factory.CreateClient().SendAsync(Post($"{{\"name\":\"{name}\",\"sessionId\":\"{sid}\"}}"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("VALIDATION_ERROR", await res.Content.ReadAsStringAsync());
        Assert.False(await _factory.WithDbAsync(db => Task.FromResult(db.AnalyticsEvents.Any(x => x.SessionId == sid))));
    }
}
