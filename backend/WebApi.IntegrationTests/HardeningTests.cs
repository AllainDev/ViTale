using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Application.Interfaces.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V3-03: IP khách trên Cloud Run, SSE không lộ lỗi kỹ thuật, /health tối giản.</summary>
[Collection("api")]
public class HardeningTests
{
    private readonly ViTaleApiFactory _factory;
    public HardeningTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>/client-logs: 20 lần/60s theo IP. Host mới ⇒ bộ đếm rate limit riêng.</summary>
    private static async Task<HttpStatusCode> PostLog(HttpClient c, string xff)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/client-logs")
        {
            Content = JsonContent.Create(new { level = "warning", message = "itest", url = "http://localhost/" }),
        };
        req.Headers.Add("X-Forwarded-For", xff);
        return (await c.SendAsync(req)).StatusCode;
    }

    [Fact]
    public async Task CloudRun_RateLimit_UsesLastXffElement()
    {
        using var host = _factory.WithWebHostBuilder(b => b.UseSetting("K_SERVICE", "vitale-api-itest"));
        var client = host.CreateClient();

        for (var i = 0; i < 20; i++)
            (await PostLog(client, $"1.1.1.{i}, 2.2.2.2")).Should().NotBe(HttpStatusCode.TooManyRequests);

        // Cùng IP cuối (dù phần đầu do client tự đổi) ⇒ bị chặn.
        (await PostLog(client, "9.9.9.9, 2.2.2.2")).Should().Be(HttpStatusCode.TooManyRequests);
        // IP cuối khác ⇒ khách khác.
        (await PostLog(client, "1.1.1.1, 3.3.3.3")).Should().NotBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task WithoutCloudRun_XffIsIgnored()
    {
        using var host = _factory.WithWebHostBuilder(b => b.UseSetting("CLOUD_RUN_TRUST_LAST_XFF", "false"));
        var client = host.CreateClient();

        for (var i = 0; i < 20; i++)
            (await PostLog(client, $"4.4.4.{i}")).Should().NotBe(HttpStatusCode.TooManyRequests);

        (await PostLog(client, "5.5.5.5")).Should().Be(HttpStatusCode.TooManyRequests, "header bị bỏ qua ⇒ dùng chung IP TCP");
    }

    [Fact]
    public async Task Health_ReturnsOnlyStatus()
    {
        var res = await _factory.CreateClient().GetAsync("/health");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.EnumerateObject().Select(p => p.Name).Should().Equal("status");
        body.GetProperty("status").GetString().Should().Be("healthy");
    }

    [Fact]
    public async Task ChatStream_ProviderThrows_SseErrorHasNoExceptionText()
    {
        using var host = _factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<IChatProvider, ThrowingProvider>()));
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host); // V3-08: chat cần đăng nhập

        var res = await client.PostAsJsonAsync("/api/v1/chat/stream", new { message = "xin chào", language = "vi" });
        var body = await res.Content.ReadAsStringAsync();

        body.Should().Contain("event: error");
        body.Should().Contain("CHAT_PROVIDER_ERROR");
        body.Should().NotContain(ThrowingProvider.Secret);
    }

    private sealed class ThrowingProvider : IChatProvider
    {
        public const string Secret = "db password=hunter2 at Npgsql.Internal";
        public string Name => "throwing";
        public int Priority => 0;
        public bool SupportsToolCalling => false;

        public Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default) =>
            Task.FromResult(new ChatCompletionResult("", Array.Empty<ToolCall>(), Name, 0, 0));

        public async IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(
            ChatCompletionRequest request, [EnumeratorCancellation] CancellationToken ct = default)
        {
            yield return new ChatStreamChunk(ChatStreamKind.Content, "Xin");
            await Task.Yield();
            throw new InvalidOperationException(Secret);
        }
    }
}
