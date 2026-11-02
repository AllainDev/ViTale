using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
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
    // Gemini 2.5 (qua slot Groq) mặc định "suy nghĩ" và token suy nghĩ ăn vào max_tokens ⇒ câu trả lời bị cụt.
    // GROQ_REASONING_EFFORT=none tắt suy nghĩ; không đặt thì không gửi trường này.
    private readonly string? _reasoningEffort =
        Environment.GetEnvironmentVariable("GROQ_REASONING_EFFORT") is { Length: > 0 } e ? e : null;
    private static readonly JsonSerializerOptions BodyJson =
        new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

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
                reasoning_effort = _reasoningEffort,
                tools = OpenAiToolWire.Tools(req.Tools),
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
                max_tokens = req.MaxTokens,
                reasoning_effort = _reasoningEffort
            };
        }

        var json = JsonSerializer.Serialize(body, BodyJson);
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
        var toolCalls = OpenAiToolWire.ParseToolCalls(choice.message?.tool_calls);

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
            reasoning_effort = _reasoningEffort,
            stream = true
        };
        var json = JsonSerializer.Serialize(body, BodyJson);

        HttpResponseMessage response;
        string? postError = null;
        try
        {
            // ResponseHeadersRead: PostAsync mặc định tải HẾT body rồi mới trả về ⇒ cả câu trả lời
            // dồn về một lúc, mất stream (chữ hiện cả cục, TTS không đọc được theo câu).
            response = await _http.SendAsync(new HttpRequestMessage(HttpMethod.Post, "chat/completions")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            }, HttpCompletionOption.ResponseHeadersRead, ct);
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
            if (OpenAiToolWire.ToolMessage(msg) is { } toolMsg)
            {
                messages.Add(toolMsg);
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
