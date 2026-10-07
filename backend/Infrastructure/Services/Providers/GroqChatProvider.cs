using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Providers;

/// <summary>
/// Groq Cloud LLM provider (OpenAI-compatible API).
/// One provider = one API key. Multiple GroqChatProvider instances rotate via ChatProviderChain.
/// </summary>
public class GroqChatProvider : IChatProvider
{
    public static readonly Regex ActionTagRegex = new(@"\[([A-Z_]+)\]", RegexOptions.Compiled);

    private readonly HttpClient _http;
    private readonly ILogger<GroqChatProvider> _logger;
    private readonly string _name;
    private readonly string _model;

    public string Name => _name;
    public int Priority { get; }
    public bool SupportsToolCalling => true;

    public GroqChatProvider(
        IHttpClientFactory factory, ILogger<GroqChatProvider> logger,
        string name, string apiKey, string baseUrl, string model, int priority)
    {
        // Create an unnamed (default) HttpClient and configure it here.
        // We set the base address and auth header manually so we don't rely
        // on named client registration matching the dynamic provider name.
        _http = factory.CreateClient();
        _http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        _http.Timeout = TimeSpan.FromSeconds(90);
        _logger = logger;
        _name = name;
        _model = model;
        Priority = priority;
    }

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest req, CancellationToken ct = default)
    {
        var messages = BuildMessages(req);

        object body;
        if (req.Tools != null && req.Tools.Count > 0)
        {
            body = new
            {
                model = _model,
                messages,
                temperature = req.Temperature,
                max_tokens = req.MaxTokens,
                tools = req.Tools.Select(t => new
                {
                    type = "function",
                    function = new
                    {
                        name = t.Name,
                        description = t.Description,
                        parameters = t.Parameters
                    }
                }).ToArray(),
                tool_choice = "auto"
            };
        }
        else
        {
            body = new
            {
                model = _model,
                messages,
                temperature = req.Temperature,
                max_tokens = req.MaxTokens
            };
        }

        var json = JsonSerializer.Serialize(body);
        _logger.LogDebug("[{Name}] request body length: {Len}", _name, json.Length);
        var response = await _http.PostAsync("chat/completions",
            new StringContent(json, Encoding.UTF8, "application/json"), ct);
        if (!response.IsSuccessStatusCode)
        {
            var errBody = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("[{Name}] Groq error {Status}: {Err}", _name, (int)response.StatusCode, errBody);
        }
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GroqResponse>(ct)
            ?? throw new InvalidOperationException("Empty Groq response");
        var choice = result.choices.First();
        var text = choice.message?.content ?? "";
        var toolCalls = ParseToolCalls(choice.message?.tool_calls);

        return new ChatCompletionResult(
            Content: text,
            ToolCalls: toolCalls,
            ProviderName: _name,
            PromptTokens: result.usage?.prompt_tokens ?? 0,
            CompletionTokens: result.usage?.completion_tokens ?? 0
        );
    }

    /// <summary>
    /// Streamed completion: gửi request với <c>stream: true</c>, đọc SSE từ Groq
    /// và yield từng chunk. Groq không trả reasoning_content (chỉ content delta),
    /// nên chỉ yield Content chunks. Tool-call delta cũng được yield khi xuất hiện.
    /// </summary>
    public async IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(
        ChatCompletionRequest req,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var messages = BuildMessages(req);
        var body = new
        {
            model = _model,
            messages,
            temperature = req.Temperature,
            max_tokens = req.MaxTokens,
            stream = true
        };
        var json = JsonSerializer.Serialize(body);

        HttpResponseMessage response;
        string? postError = null;
        try
        {
            response = await _http.PostAsync("chat/completions",
                new StringContent(json, Encoding.UTF8, "application/json"), ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{Name}] Groq stream POST failed", _name);
            postError = ex.Message;
            response = null!;
        }

        if (postError != null)
        {
            yield return new ChatStreamChunk(ChatStreamKind.Error, Delta: postError);
            yield break;
        }

        if (!response.IsSuccessStatusCode)
        {
            var errBody = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("[{Name}] Groq stream error {Status}: {Err}",
                _name, (int)response.StatusCode, errBody);
            yield return new ChatStreamChunk(
                ChatStreamKind.Error,
                Delta: $"HTTP {(int)response.StatusCode}: {errBody}",
                ProviderName: _name);
            yield break;
        }

        // SSE format: mỗi dòng `data: {json}` hoặc `data: [DONE]`.
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        int totalPromptTokens = 0;
        int totalCompletionTokens = 0;

        while (!reader.EndOfStream)
        {
            ct.ThrowIfCancellationRequested();
            var line = await reader.ReadLineAsync(ct);
            if (line is null) break;
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (!line.StartsWith("data:")) continue;

            var data = line.Substring(5).Trim();
            if (data == "[DONE]")
            {
                yield return new ChatStreamChunk(
                    ChatStreamKind.Done,
                    ProviderName: _name,
                    PromptTokens: totalPromptTokens,
                    CompletionTokens: totalCompletionTokens);
                yield break;
            }

            GroqStreamChunk? chunk;
            try
            {
                chunk = JsonSerializer.Deserialize<GroqStreamChunk>(data,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "[{Name}] Groq stream: invalid JSON chunk {Data}", _name, data);
                continue;
            }

            if (chunk?.usage is { } usage)
            {
                if (usage.prompt_tokens > 0) totalPromptTokens = usage.prompt_tokens;
                if (usage.completion_tokens > 0) totalCompletionTokens = usage.completion_tokens;
            }

            var delta = chunk?.choices?.FirstOrDefault()?.delta;
            if (delta is null) continue;

            // Content delta
            if (!string.IsNullOrEmpty(delta.content))
            {
                yield return new ChatStreamChunk(
                    ChatStreamKind.Content,
                    Delta: delta.content);
            }

            // Tool-call delta — chỉ emit chunk đầu tiên mang tool id + name;
            // controller sẽ tích luỹ arguments qua nhiều chunk.
            if (!string.IsNullOrEmpty(delta.tool_call_id))
            {
                var argsJson = ExtractToolArgsJson(delta.tool_calls);
                yield return new ChatStreamChunk(
                    ChatStreamKind.ToolCall,
                    Delta: argsJson,
                    ToolCallId: delta.tool_call_id,
                    ToolCallName: delta.tool_calls?.FirstOrDefault()?.function?.name);
            }
        }

        yield return new ChatStreamChunk(
            ChatStreamKind.Done,
            ProviderName: _name,
            PromptTokens: totalPromptTokens,
            CompletionTokens: totalCompletionTokens);
    }

    /// <summary>
    /// Xây mảng messages — dùng chung cho <see cref="CompleteAsync"/> và
    /// <see cref="CompleteStreamAsync"/>.
    /// </summary>
    private List<object> BuildMessages(ChatCompletionRequest req)
    {
        var messages = new List<object>
        {
            new { role = "system", content = req.SystemPrompt }
        };
        foreach (var msg in req.Messages)
        {
            if (msg.Role == "tool" && !string.IsNullOrEmpty(msg.ToolCallId))
            {
                messages.Add(new
                {
                    role = "tool",
                    tool_call_id = msg.ToolCallId,
                    name = msg.ToolName ?? "",
                    content = msg.Content
                });
            }
            else if (msg.Role == "assistant" && !string.IsNullOrEmpty(msg.ToolCallId))
            {
                messages.Add(new
                {
                    role = "assistant",
                    content = msg.Content,
                    tool_call_id = msg.ToolCallId
                });
            }
            else
            {
                var safeContent = msg.Role == "user" ? $"\"\"\"{msg.Content.Replace("\"", "'")}\"\"\"" : msg.Content;
                messages.Add(new { role = msg.Role, content = safeContent });
            }
        }
        return messages;
    }

    /// <summary>
    /// Tool-call delta từ Groq stream có dạng mảng <c>tool_calls: [{index, id, function: {name, arguments}}]</c>.
    /// Chỉ lấy arguments của tool-call đầu tiên — controller sẽ gộp nếu cần.
    /// </summary>
    private static string? ExtractToolArgsJson(GroqStreamToolCall[]? toolCalls)
    {
        if (toolCalls == null || toolCalls.Length == 0) return null;
        return toolCalls[0].function?.arguments;
    }

    private static IReadOnlyList<ToolCall> ParseToolCalls(JsonElement[]? calls)
    {
        if (calls == null || calls.Length == 0) return Array.Empty<ToolCall>();
        return calls.Select(c => new ToolCall(
            Id: c.GetProperty("id").GetString() ?? "",
            Name: c.GetProperty("function").GetProperty("name").GetString() ?? "",
            ArgumentsJson: c.GetProperty("function").GetProperty("arguments").GetString() ?? "{}"
        )).ToList();
    }

    // Internal response DTOs
    private class GroqResponse
    {
        public List<GroqChoice> choices { get; set; } = new();
        public GroqUsage? usage { get; set; }
    }
    private class GroqChoice
    {
        public GroqMessage? message { get; set; }
    }
    private class GroqMessage
    {
        public string? content { get; set; }
        public JsonElement[]? tool_calls { get; set; }
    }
    private class GroqUsage
    {
        public int prompt_tokens { get; set; }
        public int completion_tokens { get; set; }
    }

    // ── Streaming response (SSE chunks) ────────────────────────────────────

    private class GroqStreamChunk
    {
        public List<GroqStreamChoice>? choices { get; set; }
        public GroqUsage? usage { get; set; }
    }

    private class GroqStreamChoice
    {
        public GroqStreamDelta? delta { get; set; }
    }

    private class GroqStreamDelta
    {
        public string? content { get; set; }
        public string? tool_call_id { get; set; }
        public GroqStreamToolCall[]? tool_calls { get; set; }
    }

    private class GroqStreamToolCall
    {
        public int index { get; set; }
        public string? id { get; set; }
        public GroqStreamToolCallFunction? function { get; set; }
    }

    private class GroqStreamToolCallFunction
    {
        public string? name { get; set; }
        public string? arguments { get; set; }
    }
}
