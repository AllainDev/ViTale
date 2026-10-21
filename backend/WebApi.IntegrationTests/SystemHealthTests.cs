using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Services.Health;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>V3-21: phân loại ngưỡng, % free tier, probe Cloud Run với HTTP giả (không cần DB).</summary>
public class HealthProbeUnitTests
{
    [Theory]
    [InlineData(null, "ok")]
    [InlineData(69.9, "ok")]
    [InlineData(70.0, "warn")]
    [InlineData(90.0, "crit")]
    public void Classify_UsesThresholds(double? v, string expected) =>
        HealthStatus.Classify(v, 70, 90).Should().Be(expected);

    [Fact]
    public void Overall_IgnoresSkip_TakesWorst()
    {
        var m = new Dictionary<string, double>();
        HealthStatus.Overall([new("a", "a", "skip", "", m), new("b", "b", "warn", "", m), new("c", "c", "ok", "", m)]).Should().Be("warn");
        HealthStatus.Overall([HealthItem.Skip("a", "a", "x")]).Should().Be("ok");
    }

    [Theory]
    [InlineData(4, 0, "ok")]     // dưới sàn 5 sự kiện
    [InlineData(10, 1, "warn")]  // ×10
    [InlineData(30, 1, "crit")]  // ×30
    [InlineData(10, 5, "ok")]    // ×2
    public void SecuritySpike(double last, double avg, string expected) => SecurityProbe.Spike(last, avg).Should().Be(expected);

    private static HealthExternalSettings Settings(string? service = "vitale-api", double maxInstances = 3) =>
        new(service, "proj", 1, 0.5, maxInstances, null, null, null, "https://example.test");

    [Fact]
    public void CloudRunQuota_ComputesFreeTierPercent_ClassifiesByMonthEndProjection()
    {
        // Cuối tháng: 1,5 triệu request = 75%; 100.000 s × 1 vCPU = 55,6%; × 0,5 GiB = 13,9% ⇒ dự kiến 75% ⇒ xanh.
        var item = CloudRunQuotaProbe.Build(1_500_000, 100_000, Settings(), 1);
        item.Metrics["requestsPct"].Should().Be(75);
        item.Metrics["vcpuPct"].Should().Be(55.6);
        item.Metrics["gibPct"].Should().Be(13.9);
        item.Status.Should().Be("ok");
        // Nửa tháng đã dùng 45% ⇒ dự kiến 90% ⇒ vàng; 60% ⇒ dự kiến 120% (sẽ trả tiền) ⇒ đỏ.
        CloudRunQuotaProbe.Build(900_000, 0, Settings(), 0.5).Metrics["projectedPct"].Should().Be(90);
        CloudRunQuotaProbe.Build(900_000, 0, Settings(), 0.5).Status.Should().Be("warn");
        CloudRunQuotaProbe.Build(1_200_000, 0, Settings(), 0.5).Status.Should().Be("crit");
    }

    /// <param name="healthy">true ⇒ không 5xx, 1 instance (như production lúc rảnh).</param>
    private sealed class FakeHttp(bool healthy = false) : HttpMessageHandler, IHttpClientFactory
    {
        public List<string> Urls { get; } = [];
        public List<string> Bodies { get; } = [];
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var url = Uri.UnescapeDataString(req.RequestUri!.ToString());
            Urls.Add(url);
            if (req.Content is not null) Bodies.Add(await req.Content.ReadAsStringAsync(ct));
            string body =
                url.Contains("/graphql") ? """{"data":{"viewer":{"accounts":[{"workersInvocationsAdaptive":[{"sum":{"requests":30000,"errors":12}},{"sum":{"requests":20000,"errors":3}}]}]}}}""" :
                url.Contains("/token") ? """{"access_token":"t"}""" :
                url.Contains("request_count") && healthy ? """{"timeSeries":[{"metric":{"labels":{"response_code_class":"2xx"}},"points":[{"value":{"int64Value":"42"}}]}]}""" :
                url.Contains("request_count") ? """{"timeSeries":[{"metric":{"labels":{"response_code_class":"2xx"}},"points":[{"value":{"int64Value":"900"}}]},{"metric":{"labels":{"response_code_class":"5xx"}},"points":[{"value":{"int64Value":"100"}}]}]}""" :
                url.Contains("request_latencies") ? """{"timeSeries":[{"points":[{"value":{"doubleValue":450.0}}]}]}""" :
                url.Contains("instance_count") ? $$$"""{"timeSeries":[{"points":[{"value":{"int64Value":"{{{(healthy ? 1 : 3)}}}"}}]}]}""" :
                url.Contains("utilizations") ? """{"timeSeries":[{"points":[{"value":{"doubleValue":0.5}}]}]}""" :
                "{}";
            if (url.Contains("/token")) req.Headers.GetValues("Metadata-Flavor").Should().Contain("Google");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        }
    }

    [Fact]
    public async Task CloudflareProbe_ReadsWorkerVitaleRequestsSinceUtcMidnight()
    {
        // V4-09: site là Worker `vitale` (không phải Pages) ⇒ đọc workersInvocationsAdaptive, lọc scriptName.
        var http = new FakeHttp();
        var s = new HealthExternalSettings("vitale-api", "proj", 1, 0.5, 3, "cf-token", "acc", null, "https://example.test");

        var item = await new CloudflareProbe(http, s).ProbeAsync(CancellationToken.None);

        item.Metrics["requestsToday"].Should().Be(50000);
        item.Metrics["requestsPct"].Should().Be(50);
        item.Metrics["errors"].Should().Be(15);
        item.Status.Should().Be("ok");
        item.Summary.Should().Contain("request Worker /api hôm nay");
        var q = http.Bodies.Should().ContainSingle().Subject;
        q.Should().Contain("workersInvocationsAdaptive").And.Contain("scriptName:$s").And.Contain("\"s\":\"vitale\"")
            .And.Contain($"\"t\":\"{DateTime.UtcNow:yyyy-MM-dd}T00:00:00Z\"");
    }

    [Fact]
    public async Task CloudRunProbe_ComputesRatesFromMonitoring_AndFlagsMaxInstances()
    {
        var http = new FakeHttp();
        var item = await new CloudRunProbe(http, Settings()).ProbeAsync(CancellationToken.None);

        item.Metrics["requests1h"].Should().Be(1000);
        item.Metrics["rate5xx"].Should().Be(10);
        item.Metrics["p95Ms"].Should().Be(450);
        item.Metrics["memPct"].Should().Be(50);
        item.Status.Should().Be("crit"); // 5xx 10% > 5% và instance = max 3
        http.Urls.Should().Contain(u => u.Contains("monitoring.googleapis.com/v3/projects/proj/timeSeries") && u.Contains("service_name=\"vitale-api\""));
    }

    [Fact]
    public async Task CloudRunProbe_MaxInstancesOne_RunningInstanceIsNotCrit()
    {
        // Production chốt max-instances=1 (F2): 1 máy đang chạy là bình thường, không phải "chạm trần".
        var item = await new CloudRunProbe(new FakeHttp(healthy: true), Settings(maxInstances: 1)).ProbeAsync(CancellationToken.None);

        item.Metrics["instances"].Should().Be(1);
        item.Status.Should().Be("ok");
    }

    [Fact]
    public async Task ExternalProbes_SkipWhenNotConfigured()
    {
        var http = new FakeHttp();
        (await new CloudRunProbe(http, Settings(null)).ProbeAsync(default)).Status.Should().Be("skip");
        (await new CloudflareProbe(http, Settings()).ProbeAsync(default)).Status.Should().Be("skip");
        http.Urls.Should().BeEmpty();
    }

    [Fact]
    public async Task NeonProbe_DatabaseDown_IsCrit()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2").Options;
        await using var db = new ApplicationDbContext(opts);
        var item = await new NeonProbe(db).ProbeAsync(CancellationToken.None);
        item.Status.Should().Be("crit");
        item.Summary.Should().StartWith("Không kết nối được");
    }
}

/// <summary>V3-21: endpoint snapshot (secret), trang admin (quyền), job_runs.</summary>
[Collection("api")]
public class SystemHealthTests
{
    private readonly ViTaleApiFactory _factory;
    public SystemHealthTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Snapshot_RequiresSecret_ThenSavesAndAdminReads()
    {
        var host = _factory.WithWebHostBuilder(b => b.UseSetting("HEALTH_SNAPSHOT_SECRET", "test-health-secret"));
        var anon = host.CreateClient();
        (await anon.PostAsync("/api/v1/internal/health/snapshot", null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var wrong = new HttpRequestMessage(HttpMethod.Post, "/api/v1/internal/health/snapshot");
        wrong.Headers.Add("X-Health-Secret", "nope");
        (await anon.SendAsync(wrong)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var ok = new HttpRequestMessage(HttpMethod.Post, "/api/v1/internal/health/snapshot");
        ok.Headers.Add("X-Health-Secret", "test-health-secret");
        var res = await anon.SendAsync(ok);
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());

        var jobs = await _factory.WithDbAsync(db => db.JobRuns.Select(j => j.Job).Distinct().ToListAsync());
        jobs.Should().Contain([HealthSnapshotService.SnapshotJob, HealthSnapshotService.CleanupJob]);

        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var detail = await admin.GetFromJsonAsync<JsonElement>("/api/v1/admin/system/health/detail");
        var keys = detail.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("key").GetString()).ToList();
        keys.Should().Contain(["neon", "cloudrun", "cloudrun_quota", "r2", "cloudflare", "frontend", "minimax", "email", "security", "jobs"]);
        detail.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("key").GetString() == "neon")
            .GetProperty("status").GetString().Should().NotBe("crit");
        detail.GetProperty("live").GetProperty("dbLatencyMs").GetDouble().Should().BeGreaterThanOrEqualTo(0);
        detail.GetProperty("history").GetProperty("neon").GetArrayLength().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task HealthDetail_ManagerForbidden_AnonymousUnauthorized()
    {
        var (manager, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        (await manager.GetAsync("/api/v1/admin/system/health/detail")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await manager.PostAsync("/api/v1/admin/system/health/snapshot", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _factory.CreateClient().GetAsync("/api/v1/admin/system/health/detail")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
