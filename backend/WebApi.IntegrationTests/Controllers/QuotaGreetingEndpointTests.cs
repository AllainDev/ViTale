using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace WebApi.IntegrationTests.Controllers;

[Collection("postgres")]
public class QuotaGreetingEndpointTests : IClassFixture<ViTaleApiFactory>
{
    private readonly ViTaleApiFactory _factory;
    public QuotaGreetingEndpointTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Greeting_AnonymousCaller_Returns200WithMessage()
    {
        // [Review Focus #1] Anonymous user can still call greeting (no quota check).
        // We can't test the LLM response (no real MiniMax key, dummy Groq key returns 401),
        // but the endpoint must return 200 with a non-empty message via fallback path.
        var client = _factory.CreateCookieClient();

        var resp = await client.PostAsJsonAsync(
            "/api/v1/quota/greeting",
            new { sessionId = (Guid?)null, language = "vi" });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await resp.Content.ReadFromJsonAsync<GreetingEnvelope>();
        json.Should().NotBeNull();
        json!.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Greeting_SameClient_Twice_BothReturn200()
    {
        // [Review Focus #2] Each click = new greeting call (no quota impact).
        var client = _factory.CreateCookieClient();

        var first = await client.PostAsJsonAsync(
            "/api/v1/quota/greeting",
            new { language = "vi" });
        var second = await client.PostAsJsonAsync(
            "/api/v1/quota/greeting",
            new { language = "vi" });

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private record GreetingEnvelope(string Message, Guid? SessionId);
}