using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.DTOs.Chat;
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
    private readonly IDollOwnershipService _dolls;
    private readonly IChatQuotaService _quota;
    private readonly ILogger<ChatController> _logger;
    private readonly IErrorLogWriter _errorLog;
    private readonly IChatTextSegmenter? _segmenter;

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
        IDollOwnershipService dolls,
        IChatQuotaService quota,
        ILogger<ChatController> logger,
        IErrorLogWriter errorLog,
        IChatTextSegmenter? segmenter = null)
    {
        _errorLog = errorLog;
        _segmenter = segmenter; // F-046 (Dương): chỉ có khi đặt SEGMENTER_URL
        _sessions = sessions;
        _messages = messages;
        _checkpoints = checkpoints;
        _provider = provider;
        _promptBuilder = promptBuilder;
        _toolExecutor = toolExecutor;
        _dolls = dolls;
        _quota = quota;
        _logger = logger;
    }

    /// <summary>V3-08: lịch sử đưa vào model — tối đa 6 tin nhắn gần nhất.</summary>
    private const int HistoryTurns = 6;

    /// <summary>Khách hiện tại hoặc null (không có cookie/JWT) — chat không ném 401 chung chung.</summary>
    private Traveler? TryGetTraveler()
    {
        try { return CurrentTraveler; }
        catch (UnauthorizedException) { return null; }
    }

    /// <summary>GET /api/v1/chat/quota — V3-08: { mode, limit, remaining, resetAt } (không tốn lượt).</summary>
    [HttpGet("chat/quota")]
    public async Task<IActionResult> GetQuota(CancellationToken ct)
    {
        var q = await _quota.GetStatusAsync(TryGetTraveler(), ct);
        return Ok(new { mode = q.Mode, limit = q.Limit, remaining = q.Remaining, used = q.Used, resetAt = q.ResetAt, isPremium = q.IsPremium });
    }

    /// <summary>
    /// V3-08: kiểm tra chung cho /message và /stream — rỗng/quá dài ⇒ 400, chưa đăng nhập ⇒ 401,
    /// hết lượt/ngân sách ⇒ 403/503. Gọi TRƯỚC khi mở SSE để lỗi trả JSON.
    /// </summary>
    private async Task<(Traveler Traveler, ChatTicket Ticket)> BeginChatAsync(SendChatMessageRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ValidationException("Message cannot be empty");
        var traveler = TryGetTraveler();
        if (traveler is not { IsRegistered: true })
            throw new AppException("CHAT_LOGIN_REQUIRED", 401, "Đăng nhập để trò chuyện với Nàng Tấm.");
        var max = HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue<int?>("CHAT_MAX_INPUT_CHARS") ?? 500;
        if (request.Message.Length > max)
            throw new AppException("CHAT_MESSAGE_TOO_LONG", 400, $"Câu hỏi tối đa {max} ký tự.",
                new Dictionary<string, object> { ["max"] = max });

        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var ipHash = WebApi.Security.ClientIpHasher.HashOrNull(HttpContext.Connection.RemoteIpAddress?.ToString(), config);
        var ticket = await _quota.BeginAsync(traveler, ipHash, ct);

        if (ChatPromptBuilder.IsInjectionSuspect(request.Message))
        {
            // Vẫn trả lời theo vai; chỉ ghi cờ để thống kê (V3-19/V3-21). Không lưu nội dung câu hỏi.
            _logger.LogWarning("prompt_injection_suspect traveler={Traveler} length={Length}", traveler.Id, request.Message.Length);
            await _errorLog.WriteAsync(AppErrorLog.Create(
                traceId: WebApi.Middleware.TraceIds.Current(HttpContext), source: "server", level: "Warning",
                message: "prompt_injection_suspect", method: Request.Method, path: Request.Path.Value,
                statusCode: 200, errorCode: "PROMPT_INJECTION_SUSPECT", exceptionType: null, stack: null));
        }
        return (traveler, ticket);
    }

    /// <summary>Lịch sử ≤ <see cref="HistoryTurns"/> tin + câu hỏi mới; tin của khách luôn bọc thẻ &lt;user_message&gt;.</summary>
    private static List<ChatMessage> BuildMessages(IEnumerable<Domain.Entities.ChatMessage> history, string userMessage)
    {
        var messages = new List<ChatMessage>();
        foreach (var msg in history.TakeLast(HistoryTurns))
        {
            messages.Add(msg.Role switch
            {
                MessageRole.User => new ChatMessage("user", ChatPromptBuilder.WrapUserMessage(msg.Content)),
                MessageRole.Assistant => new ChatMessage("assistant", msg.Content),
                _ => new ChatMessage("system", msg.Content)
            });
        }
        messages.Add(new ChatMessage("user", ChatPromptBuilder.WrapUserMessage(userMessage)));
        return messages;
    }

    /// <summary>
    /// V12: tên nhân vật = tên búp bê đang chọn, CHỈ khi khách đã đăng ký và sở hữu búp bê đó;
    /// ngược lại giữ mặc định — không báo lỗi để chat không gãy.
    /// </summary>
    private async Task<string> ResolvePersonaNameAsync(Guid? dollProductId, CancellationToken ct)
    {
        if (!dollProductId.HasValue) return ChatPromptBuilder.DefaultPersonaName;
        var traveler = CurrentTraveler;
        if (!traveler.IsRegistered) return ChatPromptBuilder.DefaultPersonaName;
        var mine = await _dolls.GetMineAsync(traveler.Id, ct);
        var doll = mine.Dolls.FirstOrDefault(d => d.ProductId == dollProductId.Value);
        return doll is null ? ChatPromptBuilder.DefaultPersonaName : doll.NameVi ?? doll.NameEn;
    }

    [HttpPost("chat/message")]
    public async Task<IActionResult> SendMessage(
        [FromBody] SendChatMessageRequest request, CancellationToken ct)
    {
        var (traveler, ticket) = await BeginChatAsync(request, ct);
        try
        {
            return await SendMessageCoreAsync(request, traveler, ticket, ct);
        }
        catch
        {
            await _quota.RefundAsync(ticket, 0, CancellationToken.None);
            throw;
        }
    }

    private async Task<IActionResult> SendMessageCoreAsync(
        SendChatMessageRequest request, Traveler traveler, ChatTicket ticket, CancellationToken ct)
    {
        var language = string.IsNullOrWhiteSpace(request.Language) ? "vi" : request.Language;

        // 1. Get or create session (chỉ dùng phiên của chính mình)
        var session = await GetOrCreateSessionAsync(request, traveler, ct);

        // 2. Build context
        var ctx = new ChatPromptContext(
            UserMessage: request.Message,
            Language: language,
            GpsLat: request.GpsLat,
            GpsLon: request.GpsLon,
            CurrentCheckpointId: request.CurrentCheckpointId
        )
        {
            PersonaName = await ResolvePersonaNameAsync(request.DollProductId, ct)
        };

        // 3. Build system prompt (retrieves KB, formats sections)
        var systemPrompt = await _promptBuilder.BuildSystemPromptAsync(ctx, ct);

        // 4. Build conversation history (V3-08: ≤ 6 tin, tin khách bọc thẻ)
        var history = await _messages.GetBySessionIdAsync(session.Id, ct);
        var messages = BuildMessages(history, request.Message);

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
        var tokensUsed = firstResp.PromptTokens + firstResp.CompletionTokens;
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
            tokensUsed += secondResp.PromptTokens + secondResp.CompletionTokens;
        }
        else
        {
            finalContent = firstResp.Content;
        }

        // 8. Sanitize + parse tags
        finalContent = StripHtmlTags(finalContent);
        if (_segmenter is not null && language == "vi") finalContent = await _segmenter.SegmentAsync(finalContent, ct);
        var tags = ActionTagRegex.Matches(finalContent)
            .Select(m => m.Groups[1].Value).Distinct().ToArray();

        // 9. Save messages
        var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
        await _messages.CreateAsync(userMsg, ct);
        var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, finalContent);
        await _messages.CreateAsync(assistantMsg, ct);

        await _quota.RecordTokensAsync(ticket, tokensUsed, ct);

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
        // V3-08: kiểm đăng nhập/độ dài/lượt TRƯỚC khi mở SSE ⇒ lỗi trả JSON đúng mã.
        var (traveler, ticket) = await BeginChatAsync(request, ct);
        var completed = false;
        try
        {
            completed = await StreamCoreAsync(request, traveler, ticket, ct);
        }
        finally
        {
            if (!completed) await _quota.RefundAsync(ticket, 0, CancellationToken.None);
        }
    }

    /// <summary>Trả true khi stream xong và đã lưu câu trả lời; false ⇒ caller hoàn lượt.</summary>
    private async Task<bool> StreamCoreAsync(
        SendChatMessageRequest request, Traveler traveler, ChatTicket ticket, CancellationToken ct)
    {
        var language = string.IsNullOrWhiteSpace(request.Language) ? "vi" : request.Language;

        // SSE headers — phải set TRƯỚC khi ghi response body.
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no"; // disable proxy buffering

        // 1. Session
        var session = await GetOrCreateSessionAsync(request, traveler, ct);

        // 2. Context + history
        var ctx = new ChatPromptContext(
            UserMessage: request.Message,
            Language: language,
            GpsLat: request.GpsLat,
            GpsLon: request.GpsLon,
            CurrentCheckpointId: request.CurrentCheckpointId)
        {
            PersonaName = await ResolvePersonaNameAsync(request.DollProductId, ct)
        };
        var systemPrompt = await _promptBuilder.BuildSystemPromptAsync(ctx, ct);

        var history = await _messages.GetBySessionIdAsync(session.Id, ct);
        var messages = BuildMessages(history, request.Message);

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
        var firstCallTokens = firstResp.PromptTokens + firstResp.CompletionTokens;
        var totalPrompt = 0;
        var totalCompletion = 0;
        string finalProvider = firstResp.ProviderName;
        bool streamOk = true;
        string? streamError = null;

        try
        {
            // M3.x dùng ~150-300 token cho reasoning; để lại 1200+ cho content.
            // Temperature 0.5 thay vì 0.7 — ít lang man, trả lời nhanh hơn.
            await foreach (var chunk in _provider.CompleteStreamAsync(new ChatCompletionRequest(
                SystemPrompt: systemPrompt,
                Messages: messagesForStream,
                Tools: null,
                Model: "",
                MaxTokens: 800, // F-046 (Dương): ≥ 1000 làm MiniMax lạc sang chữ Trung/Ả Rập ở cuối
                Temperature: 0.5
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
                        _logger.LogError("Chat stream provider error: {Error}", streamError);
                        await WriteStreamErrorAsync(streamError, null);
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            streamOk = false;
            streamError = ex.Message;
            _logger.LogError(ex, "Stream failed mid-flight");
            try { await WriteStreamErrorAsync(streamError, ex); } catch { /* connection lost */ }
        }

        if (!streamOk)
        {
            // Không lưu message, đóng stream; hoàn lượt cho khách, token lượt gọi đầu vẫn tính ngân sách hệ thống.
            await _quota.RefundAsync(ticket, firstCallTokens, CancellationToken.None);
            await Response.Body.FlushAsync();
            return false;
        }

        await _quota.RecordTokensAsync(ticket, firstCallTokens + totalPrompt + totalCompletion, ct);

        // 5. Post-process: strip thinking tags + parse action tags
        var finalContent = StripHtmlTags(contentBuffer.ToString());
        if (_segmenter is not null && language == "vi")
        {
            // F-046 (Dương): tách lại từ tiếng Việt bị dính; khác bản stream ⇒ gửi bản sửa cho UI thay thế.
            var segmented = await _segmenter.SegmentAsync(finalContent, ct);
            if (segmented != finalContent)
            {
                finalContent = segmented;
                await WriteSseEvent("corrected_content", new { content = finalContent });
            }
        }
        var tags = ActionTagRegex.Matches(finalContent)
            .Select(m => m.Groups[1].Value).Distinct().ToArray();

        // 6. Save messages
        var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
        await _messages.CreateAsync(userMsg, ct);
        var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, finalContent);
        await _messages.CreateAsync(assistantMsg, ct);

        _logger.LogInformation(
            "Chat stream: provider={Provider} lang={Lang} tokens={P}/{C} tools={T}",
            finalProvider, language, totalPrompt, totalCompletion, string.Join(",", invokedTools));

        // 7. Done event with session metadata
        await WriteSseEvent("done", new
        {
            sessionId = session.Id,
            action = tags.Length > 0 ? string.Join(",", tags) : null,
            toolCalls = invokedTools,
            provider = finalProvider,
            promptTokens = totalPrompt,
            completionTokens = totalCompletion
        });
        await Response.Body.FlushAsync();
        return true;
    }

    /// <summary>Phiên chat của chính khách; id lạ / của người khác ⇒ tạo phiên mới (không đọc lịch sử người khác).</summary>
    private async Task<ChatSession> GetOrCreateSessionAsync(SendChatMessageRequest request, Traveler traveler, CancellationToken ct)
    {
        if (request.SessionId.HasValue)
        {
            var existing = await _sessions.GetByIdAsync(request.SessionId.Value, ct);
            if (existing is not null && existing.TravelerId == traveler.Id) return existing;
        }
        var session = ChatSession.Create(traveler.Id, request.CurrentCheckpointId);
        await _sessions.CreateAsync(session, ct);
        return session;
    }

    /// <summary>
    /// Ghi một SSE event theo định dạng <c>event: name\ndata: json\n\n</c>.
    /// Caller đảm bảo <see cref="Response"/> đã được cấu hình headers trước.
    /// </summary>
    /// <summary>V3-03 (D10): khách chỉ nhận mã lỗi + traceId; chi tiết vào log + app_error_logs.</summary>
    private async Task WriteStreamErrorAsync(string detail, Exception? ex)
    {
        var traceId = WebApi.Middleware.TraceIds.Current(HttpContext);
        await _errorLog.WriteAsync(Domain.Entities.AppErrorLog.Create(
            traceId: traceId, source: "server", level: "Error", message: detail,
            method: Request.Method, path: Request.Path.Value, statusCode: 200, errorCode: "CHAT_PROVIDER_ERROR",
            exceptionType: ex?.GetType().FullName, stack: ex?.ToString()));
        await WriteSseEvent("error", new { errorCode = "CHAT_PROVIDER_ERROR", traceId });
    }

    private async Task WriteSseEvent(string eventName, object data)
    {
        var json = JsonSerializer.Serialize(data);
        var bytes = Encoding.UTF8.GetBytes($"event: {eventName}\ndata: {json}\n\n");
        await Response.Body.WriteAsync(bytes);
        await Response.Body.FlushAsync();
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