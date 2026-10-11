using System.Net;
using System.Text;
using System.Text.Json;
using Application.Interfaces.Services;
using Infrastructure.Services.Providers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Application.Tests.Services;

/// <summary>V-035: MiniMax gửi tools, đọc tool_calls, và dựng message assistant+tool đúng chuẩn OpenAI.</summary>
public class MiniMaxToolCallingTests
{
    private sealed class CaptureHandler(string responseJson) : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            RequestBody = await r.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent(responseJson, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class Factory(HttpMessageHandler h) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(h);
    }

    private const string ToolCallResponse = """
        {"choices":[{"message":{"content":"","tool_calls":[{"id":"call_1","type":"function",
          "function":{"name":"get_nearby_partners","arguments":"{\"lat\":21.03}"}}]}}],
         "usage":{"prompt_tokens":10,"completion_tokens":5}}
        """;

    private static readonly ToolDefinition Tool =
        new("get_nearby_partners", "nearby", new { type = "object" });

    private static (MiniMaxChatProvider, CaptureHandler) Build(bool tools)
    {
        var h = new CaptureHandler(ToolCallResponse);
        return (new MiniMaxChatProvider(new Factory(h), NullLogger<MiniMaxChatProvider>.Instance,
            "test", "key", "http://fake/v1", "MiniMax-M3", 0, tools), h);
    }

    [Fact]
    public async Task Sends_tools_and_parses_tool_calls_when_enabled()
    {
        var (p, h) = Build(tools: true);

        var res = await p.CompleteAsync(new ChatCompletionRequest(
            "sys", new[] { new ChatMessage("user", "gần đây có gì?") }, new[] { Tool }, "", 100, 0.5));

        using var body = JsonDocument.Parse(h.RequestBody!);
        body.RootElement.GetProperty("tools")[0].GetProperty("function").GetProperty("name").GetString()
            .Should().Be("get_nearby_partners");
        res.ToolCalls.Should().ContainSingle().Which.Should().Be(
            new ToolCall("call_1", "get_nearby_partners", "{\"lat\":21.03}"));
    }

    [Fact]
    public async Task Does_not_send_tools_when_disabled()
    {
        var (p, h) = Build(tools: false);

        await p.CompleteAsync(new ChatCompletionRequest(
            "sys", new[] { new ChatMessage("user", "hi") }, new[] { Tool }, "", 100, 0.5));

        JsonDocument.Parse(h.RequestBody!).RootElement.TryGetProperty("tools", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Serializes_assistant_tool_calls_before_tool_result()
    {
        var (p, h) = Build(tools: true);
        var call = new ToolCall("call_1", "get_nearby_partners", "{}");

        await p.CompleteAsync(new ChatCompletionRequest("sys", new[]
        {
            new ChatMessage("user", "gần đây có gì?"),
            new ChatMessage("assistant", "", ToolCalls: new[] { call }),
            new ChatMessage("tool", "[]", ToolCallId: "call_1", ToolName: "get_nearby_partners"),
        }, null, "", 100, 0.5));

        var msgs = JsonDocument.Parse(h.RequestBody!).RootElement.GetProperty("messages");
        msgs[2].GetProperty("role").GetString().Should().Be("assistant");
        msgs[2].GetProperty("tool_calls")[0].GetProperty("id").GetString().Should().Be("call_1");
        msgs[3].GetProperty("role").GetString().Should().Be("tool");
        msgs[3].GetProperty("tool_call_id").GetString().Should().Be("call_1");
    }
}
