using Application.DTOs;

namespace Application.Interfaces.Services;

/// <summary>
/// One LLM chat provider (Groq, MiniMax, etc.). Implementations are
/// composed into a ChatProviderChain that handles failover.
/// </summary>
public interface IChatProvider
{
    string Name { get; }
    int Priority { get; }
    bool SupportsToolCalling { get; }

    Task<ChatCompletionResult> CompleteAsync(
        ChatCompletionRequest request, CancellationToken ct = default);

    /// <summary>
    /// Streams model output token-by-token. Emits chunks in this order:
    ///   - One or more <see cref="ChatStreamKind.Reasoning"/> chunks (model thinking)
    ///   - One or more <see cref="ChatStreamKind.Content"/> chunks (final answer)
    ///   - Optional <see cref="ChatStreamKind.ToolCall"/> chunk(s)
    ///   - Exactly one terminal <see cref="ChatStreamKind.Done"/> chunk
    /// Providers that cannot stream should throw <see cref="NotSupportedException"/>;
    /// the controller can then fall back to <see cref="CompleteAsync"/> + artificial chunks.
    /// </summary>
    IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(
        ChatCompletionRequest request, CancellationToken ct = default);
}

/// <summary>
/// One chunk of a streamed chat completion. A stream is a sequence of chunks
/// terminated by a single <see cref="ChatStreamKind.Done"/>.
/// </summary>
public enum ChatStreamKind
{
    /// <summary>Model's internal reasoning ("chain of thought"). UI should
    /// show a "thinking" indicator, NOT trigger avatar mouth animation.</summary>
    Reasoning,
    /// <summary>Final answer text delta. UI should append and trigger
    /// avatar 'talking' animation while receiving.</summary>
    Content,
    /// <summary>Model invoked a tool; controller will execute and feed result
    /// back via a second CompleteStreamAsync call.</summary>
    ToolCall,
    /// <summary>Stream finished successfully. Carries ProviderName + token counts.</summary>
    Done,
    /// <summary>Stream aborted with an error. The <see cref="ChatStreamChunk.Delta"/>
    /// field carries the error message.</summary>
    Error,
}

public record ChatStreamChunk(
    ChatStreamKind Kind,
    string? Delta = null,
    string? ToolCallId = null,
    string? ToolCallName = null,
    string? ToolCallArgsJson = null,
    string? ProviderName = null,
    int? PromptTokens = null,
    int? CompletionTokens = null);

public record ChatCompletionRequest(
    string SystemPrompt,
    IReadOnlyList<ChatMessage> Messages,
    IReadOnlyList<ToolDefinition>? Tools,
    string Model,
    int MaxTokens,
    double Temperature,
    double? TopP = null,
    double? FrequencyPenalty = null,
    double? PresencePenalty = null
);

/// <summary>
/// One message in the conversation. Supports tool-role messages with
/// tool_call_id (required by OpenAI-compatible APIs like Groq).
/// </summary>
public record ChatMessage(
    string Role,
    string Content,
    string? ToolCallId = null,
    string? ToolName = null
);

public record ChatCompletionResult(
    string Content,
    IReadOnlyList<ToolCall> ToolCalls,
    string ProviderName,
    int PromptTokens,
    int CompletionTokens
);

public record ToolCall(string Id, string Name, string ArgumentsJson);

public record ToolDefinition(
    string Name,
    string Description,
    object Parameters
);