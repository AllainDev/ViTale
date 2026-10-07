using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace WebApi.IntegrationTests.Controllers;

[Collection("postgres")]
public class AdminControllerTests : IClassFixture<ViTaleApiFactory>
{
    private readonly ViTaleApiFactory _factory;
    public AdminControllerTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task PremiumToggle_AnonymousCaller_Returns401Or403()
    {
        // [Review Focus #1] HttpClient WITHOUT admin auth — the [RequireAdminJwt]
        // attribute on AdminController must reject the call.
        var client = _factory.CreateClient();

        var resp = await client.PostAsJsonAsync(
            $"/api/v1/admin/users/{Guid.NewGuid()}/premium-toggle",
            new { plan = "monthly", action = "grant" });

        resp.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    }
}