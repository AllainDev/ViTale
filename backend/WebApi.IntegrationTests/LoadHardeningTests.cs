using System.Net;

namespace WebApi.IntegrationTests;

/// <summary>V3-22: endpoint gửi email có rate limit theo IP. (Body quá lớn ⇒ 413: ErrorLoggingTests — TestServer không áp giới hạn body.)</summary>
[Collection("api")]
public class LoadHardeningTests
{
    private readonly ViTaleApiFactory _factory;
    public LoadHardeningTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ForgotPassword_SixthCallFromSameIp_429()
    {
        var anon = _factory.CreateClient();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++)
        {
            var res = await anon.PostAsync("/api/v1/auth/forgot-password",
                new StringContent($"{{\"email\":\"nobody{i}@example.com\"}}", System.Text.Encoding.UTF8, "application/json"));
            codes.Add(res.StatusCode);
        }

        Assert.All(codes.Take(5), c => Assert.NotEqual(HttpStatusCode.TooManyRequests, c));
        Assert.Equal(HttpStatusCode.TooManyRequests, codes[5]);
    }
}
