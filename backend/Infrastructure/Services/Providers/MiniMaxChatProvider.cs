using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Application.Interfaces.Services;
using Application.Services;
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
        _http.Timeout = TimeSpan.FromSeconds(90);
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
        var body = BuildRequestBody(req, stream: false);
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

        var message = choice.message;
        var content = SanitizeContent(message?.content);

        // Fallback: nếu content rỗng (model dùng hết token cho reasoning, không kịp sinh
        // content thực), thử dùng reasoning_content làm nội dung cuối cùng để người dùng
        // không thấy trả lời trống. Vẫn qua SanitizeContent để bỏ phần suy nghĩ nội bộ.
        if (string.IsNullOrWhiteSpace(content) && !string.IsNullOrWhiteSpace(message?.reasoning_content))
        {
            _logger.LogWarning(
                "MiniMax provider '{Name}': content rỗng, fallback sang reasoning_content " +
                "(model có thể đã hết max_tokens cho reasoning)",
                _name);
            content = SanitizeContent(message.reasoning_content);
        }

        return new ChatCompletionResult(
            Content: content,
            ToolCalls: OpenAiToolWire.ParseToolCalls(message?.tool_calls),
            ProviderName: _name,
            PromptTokens: result.usage?.prompt_tokens ?? 0,
            CompletionTokens: result.usage?.completion_tokens ?? 0
        );
    }

    /// <summary>
    /// Streamed completion: gửi request với <c>stream: true</c>, đọc SSE từ MiniMax
    /// và yield từng chunk. M3.x trả reasoning_content và content trong cùng chunk
    /// (delta.reasoning_content + delta.content); M2.x trả content chứa <think>...</think>.
    /// Caller (ChatProviderChain) xử lý tool-calling loop riêng nếu cần.
    /// </summary>
    public async IAsyncEnumerable<ChatStreamChunk> CompleteStreamAsync(
        ChatCompletionRequest req,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var body = BuildRequestBody(req, stream: true);
        var json = JsonSerializer.Serialize(body);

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
            _logger.LogError(ex, "MiniMax stream POST failed");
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
            var err = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("MiniMax API {Status} at {Uri}: {Error}",
                (int)response.StatusCode, response.RequestMessage?.RequestUri, err);
            yield return new ChatStreamChunk(
                ChatStreamKind.Error,
                Delta: $"HTTP {(int)response.StatusCode}: {err}",
                ProviderName: _name);
            yield break;
        }

        // Đọc từng dòng SSE: `data: {json}` hoặc `data: [DONE]`.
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

            MiniMaxStreamChunk? chunk;
            try
            {
                chunk = JsonSerializer.Deserialize<MiniMaxStreamChunk>(data,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "MiniMax stream: invalid JSON chunk {Data}", data);
                continue;
            }

            if (chunk?.usage is { } usage)
            {
                // usage fields không nullable trong MiniMax; chỉ cập nhật khi > 0
                // để tránh chunk usage rỗng ghi đè lên giá trị đã có.
                if (usage.prompt_tokens > 0) totalPromptTokens = usage.prompt_tokens;
                if (usage.completion_tokens > 0) totalCompletionTokens = usage.completion_tokens;
            }

            var delta = chunk?.choices?.FirstOrDefault()?.delta;
            if (delta is null) continue;

            // Reasoning: M3.x trả riêng, không cần StripThinking.
            if (!string.IsNullOrEmpty(delta.reasoning_content))
            {
                yield return new ChatStreamChunk(
                    ChatStreamKind.Reasoning,
                    Delta: delta.reasoning_content);
            }

            // V-031: yield delta THÔ. Không sanitize/Trim per-chunk: Trim xoá dấu cách đầu
            // token BPE (" Gươm") ⇒ "HồGươm"; regex trên mảnh chunk không bắt được tag bị cắt đôi.
            // Controller làm sạch trên buffer đầy đủ (RunCheapPasses/CorrectAsync); FE tự lọc [WAVE]…
            if (!string.IsNullOrEmpty(delta.content))
            {
                yield return new ChatStreamChunk(ChatStreamKind.Content, Delta: delta.content);
            }
        }

        // Nếu server đóng stream mà không gửi [DONE] (không phổ biến nhưng defensive):
        yield return new ChatStreamChunk(
            ChatStreamKind.Done,
            ProviderName: _name,
            PromptTokens: totalPromptTokens,
            CompletionTokens: totalCompletionTokens);
    }

    /// <summary>
    /// Xây body request — dùng chung cho <see cref="CompleteAsync"/> và
    /// <see cref="CompleteStreamAsync"/> để đảm bảo hai luồng nhất quán.
    /// </summary>
    private object BuildRequestBody(ChatCompletionRequest req, bool stream)
    {
        var messages = new List<object>
        {
            new { role = "system", content = req.SystemPrompt }
        };
        foreach (var msg in req.Messages)
        {
            messages.Add(OpenAiToolWire.ToolMessage(msg) ?? new { role = msg.Role, content = msg.Content });
        }

        // Ép max_tokens tối thiểu 1200: model dòng M3.x (M3, M3.1-Flash-Preview) dùng
        // 200-500 token cho reasoning "low"; budget <1200 thường không còn chỗ cho content.
        // Caller có thể yêu cầu cao hơn (controller set 800 hoặc 1500 tuỳ endpoint).
        int effectiveMaxTokens = Math.Max(req.MaxTokens, 1200);

        // F-046 FIX: Thêm top_p + frequency_penalty/presence_penalty để giảm BPE-merged
        // tokens (vd: "thànhphố"). Research (OpenAI community, MiniMax blog về Sparse Token
        // Forgetting) cho thấy: low temperature + top_p ≤ 0.9 + frequency_penalty > 0
        // ép model ưu tiên token high-probability (thường có leading-space variant).
        // Default OpenAI: top_p=1.0, freq=0, pres=0 → sample quá rộng, dễ pick BPE-merged.
        // Caller chỉ định giá trị; nếu null thì KHÔNG gửi (giữ default).
        var extraParams = new Dictionary<string, object>();
        if (req.TopP.HasValue) extraParams["top_p"] = req.TopP.Value;
        if (req.FrequencyPenalty.HasValue) extraParams["frequency_penalty"] = req.FrequencyPenalty.Value;
        if (req.PresencePenalty.HasValue) extraParams["presence_penalty"] = req.PresencePenalty.Value;
        // V-032: không có flag này MiniMax KHÔNG trả usage trong stream ⇒ log tokens=0/0.
        if (stream) extraParams["stream_options"] = new { include_usage = true };
        // V-035: trước đây KHÔNG gửi tools ⇒ MINIMAX_SUPPORTS_TOOLS=true vẫn không bao giờ có tool call.
        if (SupportsToolCalling && req.Tools is { Count: > 0 })
        {
            extraParams["tools"] = OpenAiToolWire.Tools(req.Tools);
            extraParams["tool_choice"] = "auto";
        }

        // Chỉ model M2.x cần reasoning_split=true. M3.x đã trả reasoning_content
        // tách riêng khỏi content một cách tự nhiên — flag này thừa và không ảnh hưởng.
        bool useLegacyReasoningSplit = _model.StartsWith("MiniMax-M2", StringComparison.Ordinal);

        if (useLegacyReasoningSplit)
        {
            return new Dictionary<string, object>
            {
                ["model"] = _model,
                ["messages"] = messages,
                ["temperature"] = req.Temperature,
                ["max_tokens"] = effectiveMaxTokens,
                ["reasoning_split"] = true,
                ["stream"] = stream,
            }.MergeWith(extraParams);
        }

        // M3.x dùng reasoning_content natively. V-32.13b: dùng "minimal" thay vì "low"
        // để giảm thinking time user phàn nàn ("nghĩ rất lâu"). MiniMax M3.x chấp nhận
        // các giá trị "low"|"minimal"|"medium"|"high"; "minimal" bounds think time
        // xuống ~1-3s thay vì ~5-10s, vẫn đủ structure cho storytelling. Caller có thể
        // override qua ChatCompletionRequest.ReasoningEffort (env-configurable từ
        // ChatController nếu cần).
        var reasoningEffort = req.ReasoningEffort ?? "minimal";
        return new Dictionary<string, object>
        {
            ["model"] = _model,
            ["messages"] = messages,
            ["temperature"] = req.Temperature,
            ["max_tokens"] = effectiveMaxTokens,
            ["stream"] = stream,
            ["reasoning_effort"] = reasoningEffort,
        }.MergeWith(extraParams);
    }

    /// <summary>
    /// Lưới an toàn cho content chunk:
    ///   1. Strip &lt;think&gt;...&lt;/think&gt; nếu model/endpoint không tôn trọng
    ///      reasoning_split (M2.x fallback).
    ///   2. Strip MiniMax action markers dạng <c>[WAVE]</c>, <c>[POINT]</c>,
    ///      <c>[BOW]</c>, <c>[NOD]</c>… Model chèn các token này để trigger avatar
    ///      animation, nhưng API không tách riêng khỏi content stream — phải lọc
    ///      để người dùng không thấy chuỗi marker thô trong câu trả lời.
    ///   3. Strip MALFORMED markdown table — model thỉnh thoảng output dòng kiểu
    ///      `| Nội dung văn xuôi | | --- |` (mở `|` nhưng không có header/separator rows).
    ///      Frontend MessageBubble render thành `<table>` 1 ô khổng lồ, bao cả
    ///      response. Phát hiện pattern: dòng bắt đầu `|`, chứa `|`, kết thúc `|`
    ///      MÀ không có dòng tiếp theo là `| --- |` (separator chuẩn của GFM) → gỡ `|`.
    /// V-040: BỎ bước 2 cũ (xoá thẻ [WAVE]…) — controller cần thẻ để trả <c>action</c> cho avatar,
    /// FE MessageBubble tự lọc khi hiển thị. BỎ bước 4 cũ (ChatTextNormalizer) — vá chữ dính do
    /// V-031, nay chỉ còn tác dụng phụ ("TripAdvisor" → "Trip Advisor").
    /// </summary>
    private static string SanitizeContent(string? content)
    {
        if (string.IsNullOrEmpty(content)) return string.Empty;

        var cleaned = System.Text.RegularExpressions.Regex
            .Replace(content, @"<think>[\s\S]*?</think>", string.Empty,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // Strip malformed table rows: dòng `| prose | | --- |` → `prose`
        // Chỉ áp dụng khi KHÔNG có dòng kế tiếp là separator chuẩn `| --- |`
        cleaned = StripMalformedTables(cleaned);

        return cleaned.Trim();
    }

    /// <summary>
    /// Loại bỏ các dòng markdown table bị malformed (model output thiếu
    /// header/separator). Pattern: một dòng bắt đầu và kết thúc bằng `|`, có chứa
    /// ít nhất 1 `|` ở giữa, MÀ dòng tiếp theo (nếu có) không phải là separator
    /// chuẩn GFM (`| --- |` hoặc tương tự). Trường hợp hợp lệ (1 cột prose) vẫn bị
    /// xoá `|...|` — chấp nhận vì hiếm gặp và 1-cột table không có ý nghĩa.
    /// </summary>
    private static string StripMalformedTables(string text)
    {
        var lines = text.Split('\n');
        if (lines.Length < 2) return text;  // Không thể kiểm tra separator nếu chỉ 1 dòng

        var sb = new System.Text.StringBuilder(text.Length);
        bool inValidTable = false;
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();

            // Pattern 1: dòng `| prose | | --- |` ở cuối response (không có dòng sau)
            // Pattern 2: dòng `| prose |` mà dòng kế không phải separator chuẩn
            bool isTableRow = trimmed.StartsWith('|') && trimmed.EndsWith('|') && trimmed.Length >= 3;
            bool nextIsSeparator = (i + 1 < lines.Length) && IsTableSeparator(lines[i + 1]);
            // V-040: header có separator ngay sau ⇒ bảng hợp lệ; separator + các dòng dữ liệu
            // liền sau thuộc bảng đó (trước đây bị gỡ `|` ⇒ mọi bảng ở /chat/message vỡ).
            if (nextIsSeparator) inValidTable = true;
            else if (!isTableRow) inValidTable = false;

            if (isTableRow && !inValidTable)
            {
                // Strip leading + trailing `|`, giữ lại prose
                var stripped = trimmed.Trim('|').Trim();
                sb.Append(stripped);
            }
            else
            {
                sb.Append(line);
            }

            if (i < lines.Length - 1) sb.Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>
    /// Dòng separator chuẩn GFM: `| --- |` hoặc `|:---|` (align), có thể có khoảng trắng.
    /// </summary>
    private static bool IsTableSeparator(string line)
    {
        var trimmed = line.Trim();
        if (!trimmed.StartsWith('|') || !trimmed.EndsWith('|')) return false;
        // Bỏ `|` ở đầu/cuối, split, mỗi cell phải chỉ chứa `-`, `:`, space
        var inner = trimmed.Trim('|');
        foreach (var cell in inner.Split('|'))
        {
            var c = cell.Trim();
            if (c.Length == 0) continue;
            foreach (var ch in c)
            {
                if (ch != '-' && ch != ':' && ch != ' ') return false;
            }
        }
        return true;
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
        public string? reasoning_content { get; set; }
        public JsonElement[]? tool_calls { get; set; }
    }
    private class MiniMaxUsage
    {
        public int prompt_tokens { get; set; }
        public int completion_tokens { get; set; }
    }

    // ── Streaming response (SSE chunks) ────────────────────────────────────

    private class MiniMaxStreamChunk
    {
        public List<MiniMaxStreamChoice>? choices { get; set; }
        public MiniMaxUsage? usage { get; set; }
    }

    private class MiniMaxStreamChoice
    {
        public MiniMaxStreamDelta? delta { get; set; }
    }

    private class MiniMaxStreamDelta
    {
        public string? content { get; set; }
        public string? reasoning_content { get; set; }
    }
}

internal static class DictionaryExtensions
{
    public static Dictionary<string, object> MergeWith(
        this Dictionary<string, object> target, Dictionary<string, object> source)
    {
        foreach (var kv in source)
        {
            target[kv.Key] = kv.Value;
        }
        return target;
    }
}
