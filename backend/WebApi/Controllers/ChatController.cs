using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.DTOs.Tools;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Services;
using Infrastructure.Services.Providers;
using WebApi.Middleware;
using ChatMessage = Application.Interfaces.Services.ChatMessage;

namespace WebApi.Controllers;

public class ChatController : BaseController
{
    private readonly IChatSessionRepository _sessions;
    private readonly IChatMessageRepository _messages;
    private readonly ICheckpointRepository _checkpoints;
    private readonly IChatProvider _provider;
    private readonly ChatPromptBuilder _promptBuilder;
    private readonly ChatToolExecutor _toolExecutor;
    private readonly ILogger<ChatController> _logger;
    private readonly IQuotaService _quota;
    private readonly Application.Interfaces.Services.IChatTextSegmenter _segmenter;

    private static readonly Regex ActionTagRegex =
        new(@"\[(WAVE|SMILE|NOD|POINT|BOW|DANCE)\]", RegexOptions.Compiled);
    private static readonly Regex HtmlTagRegex = new(@"<[^>]+>", RegexOptions.Compiled);

    public ChatController(
        IChatSessionRepository sessions,
        IChatMessageRepository messages,
        ICheckpointRepository checkpoints,
        IChatProvider provider,
        ChatPromptBuilder promptBuilder,
        ChatToolExecutor toolExecutor,
        ILogger<ChatController> logger,
        IQuotaService quota,
        Application.Interfaces.Services.IChatTextSegmenter segmenter)
    {
        _sessions = sessions;
        _messages = messages;
        _checkpoints = checkpoints;
        _provider = provider;
        _promptBuilder = promptBuilder;
        _toolExecutor = toolExecutor;
        _logger = logger;
        _quota = quota;
        _segmenter = segmenter;
    }

    [HttpPost("chat/message")]
    public async Task<IActionResult> SendMessage(
        [FromBody] SendChatMessageRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ValidationException("Message cannot be empty");

        // Quota pre-check (throws QuotaExceededException -> 429 via middleware)
        await _quota.CheckAsync(CurrentTraveler.Id, ct);

        var language = string.IsNullOrWhiteSpace(request.Language) ? "vi" : request.Language;

        // 1. Get or create session
        ChatSession session;
        if (request.SessionId.HasValue)
        {
            session = await _sessions.GetByIdAsync(request.SessionId.Value, ct)
                      ?? ChatSession.Create(CurrentTraveler.Id, request.CurrentCheckpointId);
        }
        else
        {
            session = ChatSession.Create(CurrentTraveler.Id, request.CurrentCheckpointId);
            await _sessions.CreateAsync(session, ct);
        }

        // 2. Build context
        var ctx = new ChatPromptContext(
            UserMessage: request.Message,
            Language: language,
            GpsLat: request.GpsLat,
            GpsLon: request.GpsLon,
            CurrentCheckpointId: request.CurrentCheckpointId
        );

        // 3. Build system prompt (retrieves KB, formats sections)
        var systemPrompt = await _promptBuilder.BuildSystemPromptAsync(ctx, ct);

        // 4. Build conversation history (last 10 messages)
        var history = await _messages.GetBySessionIdAsync(session.Id, ct);
        var messages = new List<ChatMessage>();
        foreach (var msg in history.TakeLast(10))
        {
            var role = msg.Role switch
            {
                MessageRole.User => "user",
                MessageRole.Assistant => "assistant",
                _ => "system"
            };
            messages.Add(new ChatMessage(role, msg.Content));
        }
        messages.Add(new ChatMessage("user", request.Message));

        // 5. First LLM call (with tools if provider supports it)
        var supportsTools = _provider.SupportsToolCalling;
        var firstResp = await _provider.CompleteAsync(new ChatCompletionRequest(
            SystemPrompt: systemPrompt,
            Messages: messages,
            Tools: supportsTools ? ToolDefinitions.All : null,
            Model: "",
            MaxTokens: 800,
            Temperature: 0.7
        ), ct);

        // 6. Execute tool calls if any
        var invokedTools = new List<string>();
        var kbTopics = new List<string>();
        string finalContent;
        if (firstResp.ToolCalls.Count > 0 && supportsTools)
        {
            foreach (var call in firstResp.ToolCalls)
            {
                invokedTools.Add(call.Name);
                var result = await _toolExecutor.ExecuteAsync(call.Name, call.ArgumentsJson, language, ct);
                messages.Add(new ChatMessage(
                    Role: "tool",
                    Content: JsonSerializer.Serialize(result),
                    ToolCallId: call.Id,
                    ToolName: call.Name
                ));
            }

            // 7. Second LLM call with tool results
            var secondResp = await _provider.CompleteAsync(new ChatCompletionRequest(
                SystemPrompt: systemPrompt,
                Messages: messages,
                Tools: null,
                Model: "",
                MaxTokens: 800,
                Temperature: 0.7
            ), ct);
            finalContent = secondResp.Content;
        }
        else
        {
            finalContent = firstResp.Content;
        }

        // 8. Sanitize + parse tags
        finalContent = StripHtmlTags(finalContent);
        var tags = ActionTagRegex.Matches(finalContent)
            .Select(m => m.Groups[1].Value).Distinct().ToArray();

        // 9. Save messages
        var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
        await _messages.CreateAsync(userMsg, ct);
        var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, finalContent);
        await _messages.CreateAsync(assistantMsg, ct);

        // 10. Quota consume (after successful message save — LLM succeeded)
        await _quota.ConsumeAsync(CurrentTraveler.Id, ct);

        _logger.LogInformation(
            "Chat: provider={Provider} lang={Lang} tokens={P}/{C} tools={T} latency_ok",
            firstResp.ProviderName, language, firstResp.PromptTokens, firstResp.CompletionTokens,
            string.Join(",", invokedTools));

        return Ok(new
        {
            message = finalContent,
            action = tags.Length > 0 ? string.Join(",", tags) : null,
            audioUrl = (string?)null,
            toolCalls = invokedTools,
            sessionId = session.Id
        });
    }

    /// <summary>
    /// SSE endpoint trả về từng phần phản hồi của model:
    ///   event: reasoning  → model đang suy nghĩ (reasoning_content delta)
    ///   event: content    → câu trả lời đang được sinh (content delta)
    ///   event: error      → stream bị lỗi
    ///   event: done       → kết thúc; data kèm sessionId, action, toolCalls, tokens
    /// Frontend dùng event để điều khiển 3D avatar:
    ///   - reasoning → idle (chỉ hiện "đang suy nghĩ")
    ///   - content   → talking (mấp máy miệng)
    /// </summary>
    [HttpPost("chat/stream")]
    public async Task SendMessageStream(
        [FromBody] SendChatMessageRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ValidationException("Message cannot be empty");

        var language = string.IsNullOrWhiteSpace(request.Language) ? "vi" : request.Language;

        // SSE headers — phải set TRƯỚC khi ghi response body.
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no"; // disable proxy buffering

        // Quota pre-check (write SSE error + done if exhausted, then close)
        try
        {
            await _quota.CheckAsync(CurrentTraveler.Id, ct);
        }
        catch (QuotaExceededException qex)
        {
            await WriteSseEvent("error", new
            {
                errorCode = "QUOTA_EXCEEDED",
                used = qex.Used,
                limit = qex.Limit,
                windowResetsAt = qex.WindowResetsAt,
                isPremiumEligible = qex.IsPremiumEligible,
                upgradeUrl = "/subscription/upgrade",
            });
            await WriteSseEvent("done", new { sessionId = (Guid?)null, quotaExceeded = true });
            await Response.Body.FlushAsync();
            return;
        }

        // 1. Session
        ChatSession session;
        if (request.SessionId.HasValue)
        {
            session = await _sessions.GetByIdAsync(request.SessionId.Value, ct)
                      ?? ChatSession.Create(CurrentTraveler.Id, request.CurrentCheckpointId);
        }
        else
        {
            session = ChatSession.Create(CurrentTraveler.Id, request.CurrentCheckpointId);
            await _sessions.CreateAsync(session, ct);
        }

        // 2. Context + history
        var ctx = new ChatPromptContext(
            UserMessage: request.Message,
            Language: language,
            GpsLat: request.GpsLat,
            GpsLon: request.GpsLon,
            CurrentCheckpointId: request.CurrentCheckpointId);
        var systemPrompt = await _promptBuilder.BuildSystemPromptAsync(ctx, ct);

        var history = await _messages.GetBySessionIdAsync(session.Id, ct);
        var messages = new List<ChatMessage>();
        foreach (var msg in history.TakeLast(10))
        {
            var role = msg.Role switch
            {
                MessageRole.User => "user",
                MessageRole.Assistant => "assistant",
                _ => "system"
            };
            messages.Add(new ChatMessage(role, msg.Content));
        }
        messages.Add(new ChatMessage("user", request.Message));

        // 3. First non-streaming call (decide tools). Không stream vì cần full tool_calls.
        var supportsTools = _provider.SupportsToolCalling;
        var firstResp = await _provider.CompleteAsync(new ChatCompletionRequest(
            SystemPrompt: systemPrompt,
            Messages: messages,
            Tools: supportsTools ? ToolDefinitions.All : null,
            Model: "",
            MaxTokens: 800,
            Temperature: 0.7
        ), ct);

        var invokedTools = new List<string>();
        IReadOnlyList<ChatMessage> messagesForStream = messages;

        if (firstResp.ToolCalls.Count > 0 && supportsTools)
        {
            foreach (var call in firstResp.ToolCalls)
            {
                invokedTools.Add(call.Name);
                var result = await _toolExecutor.ExecuteAsync(call.Name, call.ArgumentsJson, language, ct);
                messagesForStream = messagesForStream.Concat(new[]
                {
                    new ChatMessage(
                        Role: "tool",
                        Content: JsonSerializer.Serialize(result),
                        ToolCallId: call.Id,
                        ToolName: call.Name)
                }).ToList();
            }
        }

        // 4. Stream the final response (câu trả lời thực sự)
        var contentBuffer = new StringBuilder();
        var totalPrompt = firstResp.PromptTokens;
        var totalCompletion = firstResp.CompletionTokens;
        string finalProvider = firstResp.ProviderName;
        bool streamOk = true;
        string? streamError = null;

        try
        {
            // M3.x dùng ~150-300 token cho reasoning; để lại 1200+ cho content.
            // F-046 attempt: temperature/top_p/frequency_penalty đều KHÔNG fix được
            // BPE-merged tokens. Test cả temp=0 (greedy) vẫn 365 stuck boundaries.
            // Model output BPE-merged tokens regardless of sampling strategy.
            // → Cần escalate sang PolyNorm fixer LLM hoặc switch model.
            // Tạm thời giữ 0.5 (giống trước fix) cho primary call.
            await foreach (var chunk in _provider.CompleteStreamAsync(new ChatCompletionRequest(
                SystemPrompt: systemPrompt,
                Messages: messagesForStream,
                Tools: null,
                Model: "",
                MaxTokens: 800,
                Temperature: 0.5,
                TopP: 0.9,
                FrequencyPenalty: 0.1,
                PresencePenalty: 0.0
            ), ct))
            {
                switch (chunk.Kind)
                {
                    case ChatStreamKind.Reasoning:
                        await WriteSseEvent("reasoning", new { delta = chunk.Delta });
                        break;

                    case ChatStreamKind.Content:
                        contentBuffer.Append(chunk.Delta);
                        await WriteSseEvent("content", new { delta = chunk.Delta });
                        break;

                    case ChatStreamKind.ToolCall:
                        _logger.LogWarning("Unexpected ToolCall chunk from stream (no tools expected)");
                        break;

                    case ChatStreamKind.Done:
                        if (chunk.PromptTokens.HasValue) totalPrompt = chunk.PromptTokens.Value;
                        if (chunk.CompletionTokens.HasValue) totalCompletion = chunk.CompletionTokens.Value;
                        if (!string.IsNullOrEmpty(chunk.ProviderName)) finalProvider = chunk.ProviderName;
                        break;

                    case ChatStreamKind.Error:
                        streamOk = false;
                        streamError = chunk.Delta ?? "Unknown stream error";
                        await WriteSseEvent("error", new { message = streamError });
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            streamOk = false;
            streamError = ex.Message;
            _logger.LogError(ex, "Stream failed mid-flight");
            try { await WriteSseEvent("error", new { message = streamError }); } catch { /* connection lost */ }
        }

        if (!streamOk)
        {
            // Không lưu message, đóng stream.
            await Response.Body.FlushAsync();
            return;
        }

        // 5. Post-process: strip thinking tags + parse action tags
        var rawContent = StripHtmlTags(contentBuffer.ToString());
        var tags = ActionTagRegex.Matches(rawContent)
            .Select(m => m.Groups[1].Value).Distinct().ToArray();

        // 5b. F-046: Segment Vietnamese text qua underthesea. Fix cứng stuck-word issue
        // của model MiniMax BPE (vd: "thànhphố" → "thành phố"). Timeout 3s, fallback
        // về rawContent nếu service down.
        var finalContent = await _segmenter.SegmentAsync(rawContent, ct);
        var wasSegmented = finalContent != rawContent;

        // 5c. F-046 retry-on-stuck: Nếu response vẫn còn nhiều stuck words sau segmenter,
        // gọi LLM LẦN NỮA (non-streaming) với temperature cao hơn. Sample lại có thể
        // tránh được BPE bug ở lần sinh trước. Tối đa 1 retry, chỉ khi stuck >= 3.
        // CRITICAL: retry phải NON-FATAL — nếu thất bại (timeout, network), vẫn dùng
        // response gốc và emit corrected_content bình thường. Trước đây retry throw làm
        // controller ném 500, user mất hết content đã stream.
        var stuckCount = CountStuckWords(finalContent);
        if (stuckCount >= 3)
        {
            _logger.LogWarning("F-046 retry: response has {N} stuck words, regenerating", stuckCount);
            var retryTemp = Math.Min(0.9, language == "en" ? 0.7 : 0.6);
            try
            {
                var retryResp = await _provider.CompleteAsync(new Application.Interfaces.Services.ChatCompletionRequest(
                    SystemPrompt: systemPrompt,
                    Messages: messagesForStream,
                    Tools: null,
                    Model: "",
                    MaxTokens: 1500,
                    Temperature: retryTemp,
                    TopP: 0.9,
                    FrequencyPenalty: 0.1,
                    PresencePenalty: 0.0
                ), ct);
                var retrySegmented = await _segmenter.SegmentAsync(
                    StripHtmlTags(retryResp.Content), ct);
                var retryStuck = CountStuckWords(retrySegmented);
                _logger.LogInformation("F-046 retry: first={A} stuck → retry={B} stuck",
                    stuckCount, retryStuck);
                if (retryStuck < stuckCount)
                {
                    finalContent = retrySegmented;
                    wasSegmented = true;
                    stuckCount = retryStuck;
                }
            }
            catch (Exception retryEx)
            {
                // Non-fatal: log + dùng response gốc. Đã verify stream content vẫn hữu ích
                // (segmenter đã xử lý camelCase + Vietnamese syllable boundary).
                _logger.LogWarning(retryEx, "F-046 retry failed (non-fatal), keeping original response");
            }
        }

        // Emit "corrected_content" event nếu segmenter/retry thực sự thay đổi text.
        // Frontend dùng event này để REPLACE bubble content (vì stream đã hiển thị
        // text thô với stuck words trong lúc streaming).
        if (wasSegmented)
        {
            await WriteSseEvent("corrected_content", new
            {
                content = finalContent,
            });
        }

        // 6. Save messages — lưu BẢN ĐÃ SEGMENT vào DB (DB query trả về text sạch)
        var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
        await _messages.CreateAsync(userMsg, ct);
        var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, finalContent);
        await _messages.CreateAsync(assistantMsg, ct);

        // Quota consume (after successful message save — LLM stream succeeded)
        await _quota.ConsumeAsync(CurrentTraveler.Id, ct);

        // Fetch updated quota for the done event payload
        var quotaStatus = await _quota.GetStatusAsync(CurrentTraveler.Id, ct);

        _logger.LogInformation(
            "Chat stream: provider={Provider} lang={Lang} tokens={P}/{C} tools={T} segmented={S}",
            finalProvider, language, totalPrompt, totalCompletion, string.Join(",", invokedTools), wasSegmented);

        // 7. Done event with session metadata
        await WriteSseEvent("done", new
        {
            sessionId = session.Id,
            action = tags.Length > 0 ? string.Join(",", tags) : null,
            toolCalls = invokedTools,
            provider = finalProvider,
            promptTokens = totalPrompt,
            completionTokens = totalCompletion,
            quota = new
            {
                used = quotaStatus.Used,
                limit = quotaStatus.Limit,
                remaining = quotaStatus.Remaining,
                windowResetsAt = quotaStatus.WindowResetsAt,
            },
        });
        await Response.Body.FlushAsync();
    }

    /// <summary>
    /// Ghi một SSE event theo định dạng <c>event: name\ndata: json\n\n</c>.
    /// Caller đảm bảo <see cref="Response"/> đã được cấu hình headers trước.
    /// </summary>
    private async Task WriteSseEvent(string eventName, object data)
    {
        var json = JsonSerializer.Serialize(data);
        var bytes = Encoding.UTF8.GetBytes($"event: {eventName}\ndata: {json}\n\n");
        await Response.Body.WriteAsync(bytes);
        await Response.Body.FlushAsync();
    }

    /// <summary>
    /// F-046: Đếm số stuck words bằng cách detect camelCase boundary (lowercase → uppercase).
    /// Đây là dấu hiệu chắc chắn của stuck word ("HồGươm" = 1 stuck) vì tiếng Việt
    /// không viết hoa giữa từ. Bỏ qua all-lowercase stuck (vd "thànhphố") vì không có
    /// cách nào phân biệt với từ dài 1 từ (vd "chuyênnghiệp") mà không có segmenter.
    /// Heuristic trước (đếm 4+ char lowercase runs) over-count 50x, gây retry sai.
    /// </summary>
    private static readonly Regex CamelCaseStuckRegex = new(
        @"[a-zà-ỹđ][A-ZÀ-ỸĐ]",
        RegexOptions.Compiled);

    private static int CountStuckWords(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        return CamelCaseStuckRegex.Matches(text).Count;
    }

    [HttpGet("chat/sessions/{sessionId:guid}/messages")]
    public async Task<IActionResult> GetSessionMessages(Guid sessionId, CancellationToken ct)
    {
        // C-5: IDOR guard — verify the requesting traveler owns this session.
        // Without this check, any authenticated user could read another user's chat history
        // by brute-forcing or guessing GUIDs (OWASP A01: Broken Access Control).
        var session = await _sessions.GetByIdAsync(sessionId, ct);
        if (session == null)
            return NotFound(new { error = "Session not found" });

        if (session.TravelerId != CurrentTraveler.Id)
            return StatusCode(403, new { error = "Forbidden: you do not own this session" });

        var messages = await _messages.GetBySessionIdAsync(sessionId, ct);
        return Ok(new
        {
            sessionId,
            messages = messages.Select(m => new
            {
                id = m.Id,
                role = m.Role.ToString().ToLower(),
                content = m.Content,
                createdAt = m.CreatedAt
            })
        });
    }

    private static string StripHtmlTags(string text)
        => HtmlTagRegex.Replace(text ?? "", "");
}