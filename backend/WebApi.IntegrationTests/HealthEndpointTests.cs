using System.Net;

namespace WebApi.IntegrationTests;

[Collection("api")]
public class HealthEndpointTests
{
    private readonly ViTaleApiFactory _factory;
    public HealthEndpointTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_Returns200()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/health");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Collections_Returns200_AndJsonArray()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/collections");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadAsStringAsync();
        body.TrimStart().Should().StartWith("[");
    }

    [Fact]
    public async Task SecurityHeaders_ArePresent()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/collections");

        res.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
        res.Headers.GetValues("X-Frame-Options").Should().Contain("DENY");
        res.Headers.GetValues("Referrer-Policy").Should().Contain("strict-origin-when-cross-origin");
        // V4-25
        res.Headers.GetValues("Permissions-Policy").Should().ContainSingle().Which.Should().Be("camera=(), microphone=(), geolocation=()");
        res.Headers.Contains("X-XSS-Protection").Should().BeFalse();
    }
}
