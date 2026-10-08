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
    private readonly IDollOwnershipService _dolls;
    private readonly IChatQuotaService _quota;
    private readonly ChatTextPostProcessor _postProcessor;
    private readonly ILogger<ChatController> _logger;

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
        ChatTextPostProcessor postProcessor,
        ILogger<ChatController> logger)
    {
        _sessions = sessions;
        _messages = messages;
        _checkpoints = checkpoints;
        _provider = provider;
        _promptBuilder = promptBuilder;
        _toolExecutor = toolExecutor;
        _dolls = dolls;
        _quota = quota;
        _postProcessor = postProcessor;
        _logger = logger;
    }

    /// <summary>
    /// V26: hash IP client (SHA-256 + salt env) — không lưu IP thô. Trả về null nếu thiếu.
    /// </summary>
    private string? HashClientIp()
    {
        var raw = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrEmpty(raw)) return null;
        var salt = HttpContext.RequestServices.GetService<IConfiguration>()?.GetValue<string>("GUEST_IP_HASH_KEY");
        var input = salt is null ? raw : $"{salt}:{raw}";
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }

    /// <summary>GET /api/v1/chat/quota — đọc quota còn lại (không tốn lượt).</summary>
    [HttpGet("chat/quota")]
    public async Task<IActionResult> GetQuota(CancellationToken ct)
    {
        var ipHash = HashClientIp();
        if (ipHash == null || await _quota.IsOwnerAsync(CurrentTraveler.Id, ct))
        {
            return Ok(new { limit = int.MaxValue, used = 0, remaining = int.MaxValue, windowHours = 0, isOwner = true });
        }
        var q = await _quota.GetRemainingAsync(ipHash, ct);
        return Ok(new { limit = q.Limit, used = q.Used, remaining = q.Remaining, windowHours = q.WindowHours, isOwner = false });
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
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ValidationException("Message cannot be empty");

        // V26: chủ búp bê miễn trừ; khách bị đếm theo IP.
        var ipHash = HashClientIp();
        if (ipHash != null && !await _quota.IsOwnerAsync(CurrentTraveler.Id, ct))
            await _quota.TryConsumeAsync(ipHash, ct);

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
        )
        {
            PersonaName = await ResolvePersonaNameAsync(request.DollProductId, ct)
        };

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
        // V32: Vietnamese word segmentation (chạy sau strip HTML, trước parse action tags).
        // Graceful — nếu segmenter lỗi, _postProcessor trả raw + Changed=false.
        var (syncCorrected, _) = await _postProcessor.CorrectAsync(finalContent, ct);
        finalContent = syncCorrected;
        var tags = ActionTagRegex.Matches(finalContent)
            .Select(m => m.Groups[1].Value).Distinct().ToArray();

        // 9. Save messages
        var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
        await _messages.CreateAsync(userMsg, ct);
        var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, finalContent);
        await _messages.CreateAsync(assistantMsg, ct);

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
            CurrentCheckpointId: request.CurrentCheckpointId)
        {
            PersonaName = await ResolvePersonaNameAsync(request.DollProductId, ct)
        };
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
            // Temperature 0.5 thay vì 0.7 — ít lang man, trả lời nhanh hơn.
            await foreach (var chunk in _provider.CompleteStreamAsync(new ChatCompletionRequest(
                SystemPrompt: systemPrompt,
                Messages: messagesForStream,
                Tools: null,
                Model: "",
                MaxTokens: 1500,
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
        var finalContent = StripHtmlTags(contentBuffer.ToString());
        // V32: Vietnamese word segmentation (chạy sau strip HTML, trước parse action tags).
        // Graceful — nếu segmenter lỗi, _postProcessor trả raw + Changed=false.
        var (streamCorrected, streamChanged) = await _postProcessor.CorrectAsync(finalContent, ct);
        var tags = ActionTagRegex.Matches(streamCorrected)
            .Select(m => m.Groups[1].Value).Distinct().ToArray();

        // 6. Save messages (dùng corrected để DB khớp với FE)
        var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
        await _messages.CreateAsync(userMsg, ct);
        var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, streamCorrected);
        await _messages.CreateAsync(assistantMsg, ct);

        _logger.LogInformation(
            "Chat stream: provider={Provider} lang={Lang} tokens={P}/{C} tools={T} segmented={S}",
            finalProvider, language, totalPrompt, totalCompletion, string.Join(",", invokedTools), streamChanged);

        // V32: emit corrected_content TRƯỚC done nếu text thực sự đã thay đổi
        // (frontend thay thế bubble; done chỉ đóng marker)
        if (streamChanged)
            await WriteSseEvent("corrected_content", new { content = streamCorrected });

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