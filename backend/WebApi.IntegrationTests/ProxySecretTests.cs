using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace WebApi.IntegrationTests;

/// <summary>V3-04: backend chỉ nhận request qua proxy Cloudflare khi bật REQUIRE_PROXY_SECRET.</summary>
[Collection("api")]
public class ProxySecretTests
{
    private const string Secret1 = "secret-cu-0123456789";
    private const string Secret2 = "secret-moi-9876543210";

    private readonly ViTaleApiFactory _factory;
    public ProxySecretTests(ViTaleApiFactory factory) => _factory = factory;

    private WebApplicationFactory<Program> Host(bool require) => _factory.WithWebHostBuilder(b => b
        .UseSetting("PROXY_SHARED_SECRETS", $"{Secret1}, {Secret2}")
        .UseSetting("REQUIRE_PROXY_SECRET", require ? "true" : "false"));

    private static HttpRequestMessage Get(string path, string? secret, string? realIp = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, path);
        if (secret != null) req.Headers.Add("X-ViTale-Proxy", secret);
        if (realIp != null) req.Headers.Add("X-Real-IP", realIp);
        return req;
    }

    [Fact]
    public async Task Required_MissingOrWrongSecret_Is403()
    {
        using var host = Host(require: true);
        var c = host.CreateClient();

        var missing = await c.SendAsync(Get("/api/v1/collections", null));
        missing.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await missing.Content.ReadAsStringAsync()).Should().Contain("PROXY_REQUIRED");

        (await c.SendAsync(Get("/api/v1/collections", "sai"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Required_EitherRotatingSecret_Passes()
    {
        using var host = Host(require: true);
        var c = host.CreateClient();

        (await c.SendAsync(Get("/api/v1/collections", Secret1))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await c.SendAsync(Get("/api/v1/collections", Secret2))).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Required_HealthAlwaysOpen()
    {
        using var host = Host(require: true);
        (await host.CreateClient().GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task NotRequired_RequestsWithoutSecretStillPass()
    {
        using var host = Host(require: false);
        (await host.CreateClient().SendAsync(Get("/api/v1/collections", null))).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ValidSecret_RateLimitCountsByXRealIp()
    {
        using var host = Host(require: true);
        var c = host.CreateClient();

        async Task<HttpStatusCode> Log(string ip)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/client-logs")
            {
                Content = JsonContent.Create(new { level = "warning", message = "itest", url = "http://localhost/" }),
            };
            req.Headers.Add("X-ViTale-Proxy", Secret1);
            req.Headers.Add("X-Real-IP", ip);
            return (await c.SendAsync(req)).StatusCode;
        }

        for (var i = 0; i < 20; i++) (await Log("198.51.100.1")).Should().NotBe(HttpStatusCode.TooManyRequests);
        (await Log("198.51.100.1")).Should().Be(HttpStatusCode.TooManyRequests);
        (await Log("198.51.100.2")).Should().NotBe(HttpStatusCode.TooManyRequests);
    }
}
