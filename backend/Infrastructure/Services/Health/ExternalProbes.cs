using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;

namespace Infrastructure.Services.Health;

/// <summary>Cấu hình nguồn ngoài, đọc từ biến môi trường (test truyền thẳng).</summary>
public sealed record HealthExternalSettings(
    string? CloudRunService, string? GcpProject, double VcpuPerInstance, double MemoryGibPerInstance, double? MaxInstances,
    string? CfToken, string? CfAccountId, string? CfZoneId, string FrontendUrl)
{
    public static HealthExternalSettings FromEnv(string? frontendUrl) => new(
        Environment.GetEnvironmentVariable("K_SERVICE"),
        Environment.GetEnvironmentVariable("GOOGLE_CLOUD_PROJECT") ?? Environment.GetEnvironmentVariable("GCP_PROJECT_ID"),
        HealthLimits.Env("HEALTH_CLOUD_RUN_VCPU", 1), HealthLimits.Env("HEALTH_CLOUD_RUN_MEMORY_GIB", 0.5),
        double.TryParse(Environment.GetEnvironmentVariable("HEALTH_CLOUD_RUN_MAX_INSTANCES"), CultureInfo.InvariantCulture, out var m) ? m : null,
        Environment.GetEnvironmentVariable("CF_ANALYTICS_TOKEN"), Environment.GetEnvironmentVariable("CF_ACCOUNT_ID"),
        Environment.GetEnvironmentVariable("CF_ZONE_ID"),
        (frontendUrl ?? Environment.GetEnvironmentVariable("FRONTEND_URL") ?? "https://vitale.com.vn").TrimEnd('/'));
}

/// <summary>
/// Cloud Monitoring REST bằng token của service account Cloud Run (metadata server) — không thêm package
/// <c>Google.Cloud.Monitoring.V3</c>. Cần quyền <c>roles/monitoring.viewer</c>.
/// </summary>
public sealed class CloudMonitoring(HttpClient http, HealthExternalSettings s)
{
    private const string Metadata = "http://metadata.google.internal/computeMetadata/v1/";
    private string? _token, _project;

    private async Task<string> MetaAsync(string path, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, Metadata + path);
        req.Headers.Add("Metadata-Flavor", "Google");
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadAsStringAsync(ct);
    }

    private async Task InitAsync(CancellationToken ct)
    {
        if (_token is not null) return;
        var tok = JsonDocument.Parse(await MetaAsync("instance/service-accounts/default/token", ct));
        _token = tok.RootElement.GetProperty("access_token").GetString();
        _project = s.GcpProject ?? (await MetaAsync("project/project-id", ct)).Trim();
    }

    /// <summary>Tổng hợp 1 metric trong [start, end) thành 1 điểm / nhóm. Trả (nhãn nhóm, giá trị).</summary>
    public async Task<List<(string Group, double Value)>> QueryAsync(string metric, DateTime start, DateTime end,
        string aligner, string reducer, string? groupBy, CancellationToken ct)
    {
        await InitAsync(ct);
        var period = Math.Max(60, (int)(end - start).TotalSeconds);
        var filter = $"metric.type=\"run.googleapis.com/{metric}\" AND resource.type=\"cloud_run_revision\" AND resource.labels.service_name=\"{s.CloudRunService}\"";
        var qs = new List<string>
        {
            "filter=" + Uri.EscapeDataString(filter),
            "interval.startTime=" + Uri.EscapeDataString(start.ToString("yyyy-MM-ddTHH:mm:ssZ")),
            "interval.endTime=" + Uri.EscapeDataString(end.ToString("yyyy-MM-ddTHH:mm:ssZ")),
            $"aggregation.alignmentPeriod={period}s",
            "aggregation.perSeriesAligner=" + aligner,
            "aggregation.crossSeriesReducer=" + reducer,
        };
        if (groupBy is not null) qs.Add("aggregation.groupByFields=" + Uri.EscapeDataString(groupBy));
        using var req = new HttpRequestMessage(HttpMethod.Get,
            $"https://monitoring.googleapis.com/v3/projects/{_project}/timeSeries?{string.Join('&', qs)}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        var root = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement;
        var list = new List<(string, double)>();
        if (!root.TryGetProperty("timeSeries", out var series)) return list;
        foreach (var ts in series.EnumerateArray())
        {
            var group = groupBy is not null && ts.TryGetProperty("metric", out var m) && m.TryGetProperty("labels", out var l)
                && l.TryGetProperty(groupBy.Split('.').Last(), out var g) ? g.GetString() ?? "" : "";
            var v = ts.GetProperty("points")[0].GetProperty("value");
            double val = v.TryGetProperty("int64Value", out var i) ? double.Parse(i.GetString()!, CultureInfo.InvariantCulture)
                : v.TryGetProperty("doubleValue", out var d) ? d.GetDouble()
                : v.TryGetProperty("distributionValue", out var dist) && dist.TryGetProperty("mean", out var mean) ? mean.GetDouble() : 0;
            list.Add((group, val));
        }
        return list;
    }
}

/// <summary>Cloud Run: request / 4xx / 5xx 1 giờ qua, độ trễ p50/p95/p99, instance, CPU/RAM, cold start.</summary>
public sealed class CloudRunProbe(IHttpClientFactory httpFactory, HealthExternalSettings s) : IHealthProbe
{
    public string Key => "cloudrun";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        const string title = "Backend (Cloud Run)";
        if (string.IsNullOrEmpty(s.CloudRunService)) return HealthItem.Skip(Key, title, "Không chạy trên Cloud Run (máy dev).");
        var mon = new CloudMonitoring(httpFactory.CreateClient("Health"), s);
        var now = DateTime.UtcNow;
        var hourAgo = now.AddHours(-1);
        var tenMin = now.AddMinutes(-10);

        var byClass = await mon.QueryAsync("request_count", hourAgo, now, "ALIGN_SUM", "REDUCE_SUM", "metric.labels.response_code_class", ct);
        var total = byClass.Sum(x => x.Value);
        double Rate(string c) => total > 0 ? Math.Round(byClass.Where(x => x.Group == c).Sum(x => x.Value) / total * 100, 2) : 0;
        async Task<double> One(string metric, DateTime from, string aligner, string reducer) =>
            (await mon.QueryAsync(metric, from, now, aligner, reducer, null, ct)).Select(x => x.Value).DefaultIfEmpty(0).Max();

        var p50 = await One("request_latencies", hourAgo, "ALIGN_DELTA", "REDUCE_PERCENTILE_50");
        var p95 = await One("request_latencies", hourAgo, "ALIGN_DELTA", "REDUCE_PERCENTILE_95");
        var p99 = await One("request_latencies", hourAgo, "ALIGN_DELTA", "REDUCE_PERCENTILE_99");
        var instances = await One("container/instance_count", tenMin, "ALIGN_MAX", "REDUCE_SUM");
        var cpu = await One("container/cpu/utilizations", tenMin, "ALIGN_PERCENTILE_95", "REDUCE_MAX") * 100;
        var mem = await One("container/memory/utilizations", tenMin, "ALIGN_PERCENTILE_95", "REDUCE_MAX") * 100;
        var coldStart = await One("container/startup_latencies", now.AddHours(-24), "ALIGN_DELTA", "REDUCE_PERCENTILE_95");

        var r5 = Rate("5xx");
        var status = HealthStatus.Worst(
            HealthStatus.Classify(r5, 1, 5), HealthStatus.Classify(p95, 800, 2000), HealthStatus.Classify(mem, 75, 90),
            // Trần 1 máy (F2) ⇒ máy đang chạy luôn "chạm trần"; quá tải khi đó hiện ở p95 / 5xx.
            s.MaxInstances is > 1 and var max && instances >= max ? HealthStatus.Crit : HealthStatus.Ok);
        return new HealthItem(Key, title, status,
            $"{total:N0} request/giờ, 5xx {r5}%, p95 {Math.Round(p95)} ms, {instances} instance, RAM {Math.Round(mem)}%",
            new Dictionary<string, double>
            {
                ["requests1h"] = total, ["rate4xx"] = Rate("4xx"), ["rate5xx"] = r5, ["p50Ms"] = Math.Round(p50), ["p95Ms"] = Math.Round(p95),
                ["p99Ms"] = Math.Round(p99), ["instances"] = instances, ["cpuPct"] = Math.Round(cpu, 1), ["memPct"] = Math.Round(mem, 1),
                ["coldStartP95Ms"] = Math.Round(coldStart),
            }, Primary: Math.Round(p95));
    }
}

/// <summary>
/// Hạn mức free Cloud Run tháng này: request, vCPU-giây, GiB-giây (từ thời gian instance tính tiền).
/// Màu theo mức dự kiến cuối tháng (đang dùng ÷ phần tháng đã qua): vàng ≥ 80%, đỏ ≥ 100% (sẽ phải trả tiền).
/// </summary>
public sealed class CloudRunQuotaProbe(IHttpClientFactory httpFactory, HealthExternalSettings s) : IHealthProbe
{
    public string Key => "cloudrun_quota";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        const string title = "Hạn mức free Cloud Run (tháng này)";
        if (string.IsNullOrEmpty(s.CloudRunService)) return HealthItem.Skip(Key, title, "Không chạy trên Cloud Run (máy dev).");
        var mon = new CloudMonitoring(httpFactory.CreateClient("Health"), s);
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var requests = (await mon.QueryAsync("request_count", monthStart, now, "ALIGN_SUM", "REDUCE_SUM", null, ct)).Sum(x => x.Value);
        var billable = (await mon.QueryAsync("container/billable_instance_time", monthStart, now, "ALIGN_SUM", "REDUCE_SUM", null, ct)).Sum(x => x.Value);
        // Sàn 1 ngày: đầu tháng vài request không bị nhân ×700.
        var monthFraction = Math.Max((now - monthStart).TotalDays, 1) / DateTime.DaysInMonth(now.Year, now.Month);
        return Build(requests, billable, s, monthFraction);
    }

    /// <summary>Tính % free tier — tách riêng để test. ponytail: vCPU/RAM mỗi instance lấy từ biến môi trường, không đọc cấu hình service.</summary>
    public static HealthItem Build(double requests, double billableSeconds, HealthExternalSettings s, double monthFraction)
    {
        var vcpu = billableSeconds * s.VcpuPerInstance;
        var gib = billableSeconds * s.MemoryGibPerInstance;
        var pReq = HealthLimits.Pct(requests, HealthLimits.CloudRunFreeRequests);
        var pCpu = HealthLimits.Pct(vcpu, HealthLimits.CloudRunFreeVcpuSeconds);
        var pMem = HealthLimits.Pct(gib, HealthLimits.CloudRunFreeGibSeconds);
        var worst = Math.Max(pReq, Math.Max(pCpu, pMem));
        var projected = Math.Round(worst / monthFraction, 1);
        string Line(string name, double used, double limit) =>
            $"{name}: {used:N0} / {limit:N0} (dự kiến cuối tháng {used / monthFraction:N0})";
        return new HealthItem("cloudrun_quota", "Hạn mức free Cloud Run (tháng này)", HealthStatus.Classify(projected, 80, 100),
            $"Request {pReq}%, vCPU-giây {pCpu}%, GiB-giây {pMem}% của free tier — dự kiến cuối tháng {projected}%",
            new Dictionary<string, double>
            {
                ["requests"] = requests, ["vcpuSeconds"] = Math.Round(vcpu), ["gibSeconds"] = Math.Round(gib),
                ["requestsPct"] = pReq, ["vcpuPct"] = pCpu, ["gibPct"] = pMem, ["projectedPct"] = projected,
            }, Primary: worst,
            Lines:
            [
                Line("Request", requests, HealthLimits.CloudRunFreeRequests),
                Line("vCPU-giây", vcpu, HealthLimits.CloudRunFreeVcpuSeconds),
                Line("GiB-giây", gib, HealthLimits.CloudRunFreeGibSeconds),
            ]);
    }
}

/// <summary>
/// Proxy Cloudflare (V4-09: Worker `vitale`, chỉ /api/* chạy code): request Worker từ 00:00 UTC hôm nay so với 100k/ngày
/// (hạn mức Workers Free tính theo ngày UTC), tỉ lệ 502/504 của /api/* 24 h.
/// </summary>
public sealed class CloudflareProbe(IHttpClientFactory httpFactory, HealthExternalSettings s) : IHealthProbe
{
    public string Key => "cloudflare";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        const string title = "Proxy Cloudflare";
        if (string.IsNullOrEmpty(s.CfToken) || string.IsNullOrEmpty(s.CfAccountId))
            return HealthItem.Skip(Key, title, "Chưa đặt CF_ANALYTICS_TOKEN / CF_ACCOUNT_ID.");
        var http = httpFactory.CreateClient("Health");
        var since = DateTime.UtcNow.Date.ToString("yyyy-MM-ddTHH:mm:ssZ");
        var acc = await GraphQlAsync(http, s.CfToken!,
            "query($a:String!,$t:Time!,$s:String!){viewer{accounts(filter:{accountTag:$a}){workersInvocationsAdaptive(limit:1000,filter:{datetime_geq:$t,scriptName:$s}){sum{requests errors}}}}}",
            new { a = s.CfAccountId, t = since, s = "vitale" }, ct);
        double requests = 0, errors = 0;
        foreach (var g in acc.GetProperty("viewer").GetProperty("accounts")[0].GetProperty("workersInvocationsAdaptive").EnumerateArray())
        {
            requests += g.GetProperty("sum").GetProperty("requests").GetDouble();
            errors += g.GetProperty("sum").GetProperty("errors").GetDouble();
        }

        double? badRate = null;
        if (!string.IsNullOrEmpty(s.CfZoneId))
        {
            var zone = await GraphQlAsync(http, s.CfToken!,
                "query($z:String!,$t:Time!){viewer{zones(filter:{zoneTag:$z}){httpRequestsAdaptiveGroups(limit:100,filter:{datetime_geq:$t,clientRequestPath_like:\"/api/%\"}){count dimensions{edgeResponseStatus}}}}}",
                new { z = s.CfZoneId, t = DateTime.UtcNow.AddHours(-24).ToString("yyyy-MM-ddTHH:mm:ssZ") }, ct);
            var rows = zone.GetProperty("viewer").GetProperty("zones")[0].GetProperty("httpRequestsAdaptiveGroups").EnumerateArray()
                .Select(r => (Status: r.GetProperty("dimensions").GetProperty("edgeResponseStatus").GetInt32(), Count: r.GetProperty("count").GetDouble())).ToList();
            var all = rows.Sum(r => r.Count);
            badRate = all > 0 ? Math.Round(rows.Where(r => r.Status is 502 or 504).Sum(r => r.Count) / all * 100, 2) : 0;
        }

        var pct = HealthLimits.Pct(requests, HealthLimits.CloudflareFreeRequestsPerDay);
        var status = HealthStatus.Worst(HealthStatus.Classify(pct, 60, 85), HealthStatus.Classify(badRate, 1, 5));
        var metrics = new Dictionary<string, double> { ["requestsToday"] = requests, ["requestsPct"] = pct, ["errors"] = errors };
        if (badRate is { } b) metrics["rate502_504"] = b;
        return new HealthItem(Key, title, status,
            $"{requests:N0} / {HealthLimits.CloudflareFreeRequestsPerDay:N0} request Worker /api hôm nay ({pct}%)" + (badRate is { } br ? $", 502/504: {br}%" : ""),
            metrics, Primary: pct, Note: string.IsNullOrEmpty(s.CfZoneId) ? "Đặt CF_ZONE_ID để đo tỉ lệ 502/504." : null);
    }

    private static async Task<JsonElement> GraphQlAsync(HttpClient http, string token, string query, object variables, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.cloudflare.com/client/v4/graphql")
        { Content = JsonContent.Create(new { query, variables }) };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        var root = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement;
        if (root.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Array && errs.GetArrayLength() > 0)
            throw new InvalidOperationException("Cloudflare GraphQL: " + errs[0].GetProperty("message").GetString());
        return root.GetProperty("data");
    }
}

/// <summary>R2: dung lượng + số object so với 10 GB free. Liệt kê cả bucket ⇒ đo 1 lần/giờ.</summary>
public sealed class R2Probe(IStorageService storage) : IHealthProbe
{
    public string Key => "r2";
    public TimeSpan Interval => TimeSpan.FromHours(1);

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        const string title = "Kho ảnh / model (R2)";
        if (!storage.IsConfigured) return HealthItem.Skip(Key, title, "Chưa cấu hình R2.");
        var (bytes, objects) = await storage.GetUsageAsync(ct);
        var pct = HealthLimits.Pct(bytes, HealthLimits.R2FreeBytes);
        return new HealthItem(Key, title, HealthStatus.Classify(pct, 70, 90),
            $"{NeonProbe.Mb(bytes)} / 10 GB ({pct}%), {objects:N0} object",
            new Dictionary<string, double> { ["bytes"] = bytes, ["objects"] = objects, ["pct"] = pct }, Primary: pct);
    }
}

/// <summary>Frontend: trang chủ trả 200 + thời gian; phiên bản đang chạy từ /version.json.</summary>
public sealed class FrontendProbe(IHttpClientFactory httpFactory, HealthExternalSettings s) : IHealthProbe
{
    public string Key => "frontend";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        const string title = "Website (frontend)";
        var http = httpFactory.CreateClient("Health");
        var sw = Stopwatch.StartNew();
        using var res = await http.GetAsync(s.FrontendUrl + "/en", ct);
        var ms = sw.ElapsedMilliseconds;
        string? version = null;
        try
        {
            var v = await http.GetFromJsonAsync<JsonElement>(s.FrontendUrl + "/version.json", ct);
            version = $"{v.GetProperty("commit").GetString()} ({v.GetProperty("builtAt").GetString()})";
        }
        catch { /* bản cũ chưa có version.json */ }
        var status = !res.IsSuccessStatusCode ? HealthStatus.Crit : HealthStatus.Classify(ms, 1500, double.MaxValue);
        return new HealthItem(Key, title, status,
            $"{(int)res.StatusCode} trong {ms} ms — phiên bản {version ?? "chưa rõ"}",
            new Dictionary<string, double> { ["status"] = (int)res.StatusCode, ["ms"] = ms }, Primary: ms, Note: version);
    }
}
