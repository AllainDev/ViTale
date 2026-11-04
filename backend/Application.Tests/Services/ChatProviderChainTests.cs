using Application.Interfaces.Services;
using Domain.Exceptions;
using Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Application.Tests.Services;

public class ChatProviderChainTests
{
    private class FakeProvider : IChatProvider
    {
        public string Name { get; }
        public int Priority { get; }
        public bool SupportsToolCalling => true;
        public int CallCount { get; private set; }
        public Func<int, ChatCompletionResult>? OnCall { get; set; }

        public FakeProvider(string name, int priority, Func<int, ChatCompletionResult>? onCall = null)
        {
            Name = name;
            Priority = priority;
            OnCall = onCall;
        }

        public Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest req, CancellationToken ct = default)
        {
            CallCount++;
            if (OnCall != null) return Task.FromResult(OnCall(CallCount));
            return Task.FromResult(new ChatCompletionResult("ok", Array.Empty<ToolCall>(), Name, 0, 0));
        }

        public IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(ChatCompletionRequest req, CancellationToken ct = default)
        {
            // FakeProvider không dùng cho test streaming; nếu bị gọi thì fail rõ ràng.
            throw new NotSupportedException("FakeProvider does not support streaming");
        }
    }

    [Fact]
    public async Task CompleteAsync_CallsPrimaryProvider_WhenItSucceeds()
    {
        var primary = new FakeProvider("primary", 0);
        var fallback = new FakeProvider("fallback", 1);
        var chain = new ChatProviderChain(new[] { primary, fallback }, NullLogger<ChatProviderChain>.Instance);

        var result = await chain.CompleteAsync(new ChatCompletionRequest(
            "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7));

        result.ProviderName.Should().Be("primary");
        primary.CallCount.Should().Be(1);
        fallback.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task CompleteAsync_FallsBackToSecondary_WhenPrimaryThrows()
    {
        var primary = new FakeProvider("primary", 0, _ => throw new HttpRequestException("fail"));
        var fallback = new FakeProvider("fallback", 1);
        var chain = new ChatProviderChain(new[] { primary, fallback }, NullLogger<ChatProviderChain>.Instance);

        var result = await chain.CompleteAsync(new ChatCompletionRequest(
            "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7));

        result.ProviderName.Should().Be("fallback");
        primary.CallCount.Should().Be(1);
        fallback.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task CompleteAsync_ThrowsAiServiceException_WhenAllProvidersFail()
    {
        var p1 = new FakeProvider("p1", 0, _ => throw new HttpRequestException("fail1"));
        var p2 = new FakeProvider("p2", 1, _ => throw new HttpRequestException("fail2"));
        var chain = new ChatProviderChain(new[] { p1, p2 }, NullLogger<ChatProviderChain>.Instance);

        var act = () => chain.CompleteAsync(new ChatCompletionRequest(
            "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7));

        var ex = (await act.Should().ThrowAsync<AiServiceException>()).Which;

        // Cả hai provider đều phải được thử trước khi bỏ cuộc
        p1.CallCount.Should().Be(1);
        p2.CallCount.Should().Be(1);
        ex.Message.Should().Contain("All AI providers are currently unavailable");
    }

    [Fact]
    public async Task CompleteAsync_DoesNotFallback_OnNonRetryableError()
    {
        var primary = new FakeProvider("primary", 0, _ => throw new ArgumentException("bad arg"));
        var fallback = new FakeProvider("fallback", 1);
        var chain = new ChatProviderChain(new[] { primary, fallback }, NullLogger<ChatProviderChain>.Instance);

        // Lỗi non-retryable được bọc thành AiServiceException và DỪNG NGAY,
        // provider fallback không được gọi.
        var act = () => chain.CompleteAsync(new ChatCompletionRequest(
            "sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7));

        var ex = (await act.Should().ThrowAsync<AiServiceException>()).Which;

        primary.CallCount.Should().Be(1);
        fallback.CallCount.Should().Be(0, "lỗi non-retryable phải dừng chuỗi ngay, không fallback");
        ex.Message.Should().Contain("primary");
    }

    private static ChatCompletionRequest Req() => new("sys", Array.Empty<ChatMessage>(), null, "model", 100, 0.7);

    // 05/11: MiniMax hết Token Plan trả 429 (code 2056) ⇒ phải sang Groq, không 503 cả chat.
    [Theory]
    [InlineData(System.Net.HttpStatusCode.TooManyRequests)]
    [InlineData(System.Net.HttpStatusCode.BadGateway)]
    [InlineData(System.Net.HttpStatusCode.ServiceUnavailable)]
    public async Task CompleteAsync_FallsBack_On429And5xx(System.Net.HttpStatusCode status)
    {
        var primary = new FakeProvider("primary", 0, _ => throw new HttpRequestException("quota", null, status));
        var fallback = new FakeProvider("fallback", 1);
        var chain = new ChatProviderChain(new[] { primary, fallback }, NullLogger<ChatProviderChain>.Instance);

        (await chain.CompleteAsync(Req())).ProviderName.Should().Be("fallback");
    }

    [Theory]
    [InlineData(System.Net.HttpStatusCode.BadRequest)]
    [InlineData(System.Net.HttpStatusCode.Unauthorized)]
    public async Task CompleteAsync_DoesNotFallback_OnOther4xx(System.Net.HttpStatusCode status)
    {
        var primary = new FakeProvider("primary", 0, _ => throw new HttpRequestException("bad", null, status));
        var fallback = new FakeProvider("fallback", 1);
        var chain = new ChatProviderChain(new[] { primary, fallback }, NullLogger<ChatProviderChain>.Instance);

        await ((Func<Task>)(() => chain.CompleteAsync(Req()))).Should().ThrowAsync<AiServiceException>();
        fallback.CallCount.Should().Be(0);
    }

    private sealed class StreamFake(string name, int priority, params ChatStreamChunk[] chunks) : IChatProvider
    {
        public string Name => name;
        public int Priority => priority;
        public bool SupportsToolCalling => false;
        public int Streams { get; private set; }
        public Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest req, CancellationToken ct = default) =>
            throw new NotSupportedException();
        public async IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(ChatCompletionRequest req,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            Streams++;
            foreach (var c in chunks) { await Task.Yield(); yield return c; }
        }
    }

    private static async Task<List<ChatStreamChunk>> Collect(IAsyncEnumerable<ChatStreamChunk> s)
    {
        var all = new List<ChatStreamChunk>();
        await foreach (var c in s) all.Add(c);
        return all;
    }

    [Fact]
    public async Task Stream_FirstChunkError_FallsBackToNext_WithoutLeakingError()
    {
        var primary = new StreamFake("minimax", 0, new ChatStreamChunk(ChatStreamKind.Error, "HTTP 429: Token Plan usage limit reached"));
        var fallback = new StreamFake("groq", 1, new ChatStreamChunk(ChatStreamKind.Content, "Xin chào"));
        var chain = new ChatProviderChain(new IChatProvider[] { primary, fallback }, NullLogger<ChatProviderChain>.Instance);

        var chunks = await Collect(chain.CompleteStreamAsync(Req()));

        chunks.Should().ContainSingle().Which.Should().Be(new ChatStreamChunk(ChatStreamKind.Content, "Xin chào"));
        fallback.Streams.Should().Be(1);
    }

    [Fact]
    public async Task Stream_LastProviderError_IsPassedThrough()
    {
        var only = new StreamFake("minimax", 0, new ChatStreamChunk(ChatStreamKind.Error, "HTTP 429: quota"));
        var chain = new ChatProviderChain(new IChatProvider[] { only }, NullLogger<ChatProviderChain>.Instance);

        var chunks = await Collect(chain.CompleteStreamAsync(Req()));

        chunks.Should().ContainSingle().Which.Kind.Should().Be(ChatStreamKind.Error);
    }
}