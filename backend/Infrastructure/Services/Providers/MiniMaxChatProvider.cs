using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Providers;

/// <summary>
/// MiniMax (minimax.chat) LLM provider. Assumes OpenAI-compatible API.
/// If MiniMax doesn't support tool calling, set SupportsToolCalling=false;
/// ChatToolExecutor will skip tool flow for responses from this provider.
/// </summary>
public class MiniMaxChatProvider : IChatProvider
{
    private readonly HttpClient _http;
    private readonly ILogger<MiniMaxChatProvider> _logger;
    private readonly string _name;
    private readonly string _model;

    public string Name => _name;
    public int Priority { get; }
    public bool SupportsToolCalling { get; }

    public MiniMaxChatProvider(
        IHttpClientFactory factory, ILogger<MiniMaxChatProvider> logger,
        string name, string apiKey, string baseUrl, string model, int priority,
        bool supportsToolCalling)
    {
        _http = factory.CreateClient("MiniMaxProvider_" + name);
        if (_http.BaseAddress == null)
            _http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        _http.Timeout = TimeSpan.FromSeconds(30);
        _logger = logger;
        _name = name;
        _model = model;
        Priority = priority;
        SupportsToolCalling = supportsToolCalling;

        _logger.LogInformation(
            "MiniMax provider '{Name}' ready: {BaseAddress} model={Model} tools={Tools}",
            _name, _http.BaseAddress, _model, SupportsToolCalling);
    }

    public async Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest req, CancellationToken ct = default)
    {
        // Same wire format as OpenAI/Groq. If MiniMax uses a different format,
        // customize here.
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
            else
            {
                messages.Add(new { role = msg.Role, content = msg.Content });
            }
        }

        object body = new
        {
            model = _model,
            messages,
            temperature = req.Temperature,
            max_tokens = req.MaxTokens,
            // Model dòng M2.x luôn "suy nghĩ" và mặc định nhét phần suy nghĩ vào
            // content dưới dạng <think>...</think>. reasoning_split=true tách phần đó
            // sang reasoning_details để content chỉ còn câu trả lời cho người dùng.
            reasoning_split = true
        };

        var json = JsonSerializer.Serialize(body);

        // BaseAddress đã kết thúc bằng ".../v1/" (xem constructor), nên đường dẫn
        // tương đối KHÔNG được lặp lại "v1/" — giống hệt GroqChatProvider.
        var response = await _http.PostAsync("chat/completions",
            new StringContent(json, Encoding.UTF8, "application/json"), ct);

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("MiniMax API {Status} at {Uri}: {Error}",
                (int)response.StatusCode, response.RequestMessage?.RequestUri, err);

            // Truyền StatusCode để ChatProviderChain.IsRetryable phân loại ĐÚNG:
            // lỗi HTTP (401/404/429) là non-retryable, không phải sự cố mạng.
            throw new HttpRequestException(
                $"MiniMax API {response.StatusCode}: {err}", null, response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<MiniMaxResponse>(ct)
            ?? throw new InvalidOperationException("Empty MiniMax response");
        var choice = result.choices.First();

        return new ChatCompletionResult(
            Content: StripThinking(choice.message?.content),
            ToolCalls: Array.Empty<ToolCall>(),
            ProviderName: _name,
            PromptTokens: result.usage?.prompt_tokens ?? 0,
            CompletionTokens: result.usage?.completion_tokens ?? 0
        );
    }

    /// <summary>
    /// Lưới an toàn: nếu API vẫn trả &lt;think&gt;...&lt;/think&gt; trong content
    /// (ví dụ model/endpoint không tôn trọng reasoning_split), bỏ phần đó đi để
    /// người dùng không thấy suy nghĩ nội bộ của model.
    /// </summary>
    private static string StripThinking(string? content)
    {
        if (string.IsNullOrEmpty(content)) return string.Empty;
        return System.Text.RegularExpressions.Regex
            .Replace(content, @"<think>[\s\S]*?</think>", string.Empty,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            .Trim();
    }

    private class MiniMaxResponse
    {
        public List<MiniMaxChoice> choices { get; set; } = new();
        public MiniMaxUsage? usage { get; set; }
    }
    private class MiniMaxChoice
    {
        public MiniMaxMessage? message { get; set; }
    }
    private class MiniMaxMessage
    {
        public string? content { get; set; }
    }
    private class MiniMaxUsage
    {
        public int prompt_tokens { get; set; }
        public int completion_tokens { get; set; }
    }
}
