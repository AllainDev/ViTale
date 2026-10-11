using System.Net;
using System.Text;
using System.Text.Json;
using Application.Interfaces.Services;
using Infrastructure.Services.Providers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Application.Tests.Services;

/// <summary>V-040: SanitizeContent (đường non-stream: /chat/message) không được phá nội dung hợp lệ.</summary>
public class MiniMaxSanitizeTests
{
    private sealed class JsonHandler(string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } }),
                    Encoding.UTF8, "application/json")
            });
    }

    private sealed class Factory(HttpMessageHandler h) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(h);
    }

    private static Task<ChatCompletionResult> Complete(string modelContent) =>
        new MiniMaxChatProvider(new Factory(new JsonHandler(modelContent)), NullLogger<MiniMaxChatProvider>.Instance,
                "test", "key", "http://fake/v1", "MiniMax-M3", 0, false)
            .CompleteAsync(new ChatCompletionRequest("sys", Array.Empty<ChatMessage>(), null, "", 100, 0.5));

    [Fact]
    public async Task Keeps_valid_markdown_table_action_tag_and_brand_names()
    {
        const string md = "Gợi ý:\n\n| Tên | Giá |\n|---|---|\n| **Phở Thìn** | 50k |\n| **Phở Hòa** | 60k |\n\nXem TripAdvisor nhé. [POINT]";

        (await Complete(md)).Content.Should().Be(md);
    }

    [Fact]
    public async Task Still_strips_single_malformed_table_row()
    {
        (await Complete("Mở đầu\n| Nội dung văn xuôi |\nKết")).Content.Should().Be("Mở đầu\nNội dung văn xuôi\nKết");
    }
}
