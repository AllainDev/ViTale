using System.Runtime.CompilerServices;
using Application.Interfaces.Services;

namespace Infrastructure.Services.Providers;

/// <summary>
/// V3-22: provider giả cho kiểm thử tải — không gọi MiniMax (không đốt quota). Chỉ bật khi
/// <c>AI_PROVIDER=mock</c> VÀ <c>ASPNETCORE_ENVIRONMENT</c> là <c>Development</c> hoặc <c>LoadTest</c> (xem ChatProviderChainBuilder).
/// Độ trễ giả lập ~ model thật: <c>MOCK_CHAT_DELAY_MS</c> (mặc định 400).
/// </summary>
public sealed class MockChatProvider : IChatProvider
{
    private const string Answer = "Xin chào! Mình là Nàng Tấm. Đây là câu trả lời giả lập cho kiểm thử tải.";
    private static readonly int DelayMs = int.TryParse(Environment.GetEnvironmentVariable("MOCK_CHAT_DELAY_MS"), out var d) ? d : 400;

    public string Name => "mock";
    public int Priority => 0;
    public bool SupportsToolCalling => false;

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default)
    {
        await Task.Delay(DelayMs, ct);
        return new ChatCompletionResult(Answer, [], Name, 200, 40);
    }

    public async IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(ChatCompletionRequest request, [EnumeratorCancellation] CancellationToken ct = default)
    {
        await Task.Delay(DelayMs / 2, ct);
        foreach (var word in Answer.Split(' '))
        {
            await Task.Delay(DelayMs / 20, ct);
            yield return new ChatStreamChunk(ChatStreamKind.Content, word + " ");
        }
        yield return new ChatStreamChunk(ChatStreamKind.Done, ProviderName: Name, PromptTokens: 200, CompletionTokens: 40);
    }
}
