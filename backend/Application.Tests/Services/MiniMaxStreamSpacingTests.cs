using System.Net;
using System.Text;
using System.Text.Json;
using Application.Interfaces.Services;
using Infrastructure.Services.Providers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Application.Tests.Services;

public class MiniMaxStreamSpacingTests
{
    private sealed class SseHandler(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent(body, Encoding.UTF8, "text/event-stream") });
    }

    private sealed class Factory(HttpMessageHandler h) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(h);
    }

    private static string Sse(string delta) =>
        "data: " + JsonSerializer.Serialize(new { choices = new[] { new { delta = new { content = delta } } } }) + "\n\n";

    [Fact]
    public async Task Stream_keeps_token_leading_spaces_and_split_action_tags()
    {
        var body = Sse("Hồ") + Sse(" Gươm") + Sse(" đẹp [WA") + Sse("VE]") + "data: [DONE]\n\n";
        var provider = new MiniMaxChatProvider(
            new Factory(new SseHandler(body)), NullLogger<MiniMaxChatProvider>.Instance,
            "test", "key", "http://fake/v1", "MiniMax-M3", 0, false);

        var sb = new StringBuilder();
        await foreach (var c in provider.CompleteStreamAsync(new ChatCompletionRequest(
            "sys", Array.Empty<ChatMessage>(), null, "", 100, 0.5)))
            if (c.Kind == ChatStreamKind.Content) sb.Append(c.Delta);

        sb.ToString().Should().Be("Hồ Gươm đẹp [WAVE]");
    }
}
