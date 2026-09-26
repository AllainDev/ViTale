using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace WebApi.IntegrationTests;

/// <summary>Hồi quy cho TASK-02 (exception trùng tên) ở tầng HTTP thật.</summary>
[Collection("api")]
public class ErrorHandlingTests
{
    private readonly ViTaleApiFactory _factory;
    public ErrorHandlingTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task EmptyChatMessage_Returns400_NotServerError()
    {
        var client = _factory.CreateCookieClient();

        var res = await client.PostAsJsonAsync("/api/v1/chat/message", new { message = "" });

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest,
            "ValidationException phải ánh xạ thành 400, không phải 500");

        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("errorCode").GetString().Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task RefreshWithoutCookie_Returns401_NotServerError()
    {
        var client = _factory.CreateClient();

        var res = await client.PostAsync("/api/v1/auth/refresh", null);

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("errorCode").GetString().Should().Be("UNAUTHORIZED");
    }

    [Fact]
    public async Task ErrorResponse_NeverLeaksStackTrace()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsync("/api/v1/auth/refresh", null);

        var body = await res.Content.ReadAsStringAsync();
        body.Should().NotContain("at WebApi.");
        body.Should().NotContain("System.");
        body.Should().NotContain("StackTrace");
    }
}
