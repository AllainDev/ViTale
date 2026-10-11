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
    private readonly ITextToSpeechService _tts;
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
        ITextToSpeechService tts,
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
        _tts = tts;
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
    /// V-32.8c: Phát hiện ngôn ngữ câu hỏi user (priority 1), fallback sang FE toggle (priority 2).
    ///
    /// <para>Heuristic: Tiếng Việt được nhận diện bằng (a) chữ có dấu thanh + dấu mũ/hooks (ă, â, ê, ô, ơ, ư, đ)
    /// HOẶC (b) ≥ 3 trong tập từ khóa Việt phổ biến. Tiếng Anh khi ≥ 70% token là alphabet A-Z.</para>
    ///
    /// <para>Quy tắc ưu tiên theo yêu cầu V-32.8c của user:
    /// <list type="number">
    ///   <item>Nếu detect từ câu hỏi ra "vi" hoặc "en" → dùng ngôn ngữ đó.</item>
    ///   <item>Nếu không detect được (câu ngắn, không dấu, không keyword) → fallback FE toggle.</item>
    ///   <item>Nếu FE toggle cũng trống → mặc định "vi".</item>
    /// </list></para>
    /// </summary>
    internal static string ResolveUserLanguage(string? userMessage, string? toggleLanguage)
    {
        var detected = DetectUserLanguage(userMessage);
        if (detected != null) return detected;
        if (!string.IsNullOrWhiteSpace(toggleLanguage)) return toggleLanguage!;
        return "vi";
    }

    /// <summary>
    /// Detect primary language of a user message. Returns "vi", "en", or null if uncertain.
    /// </summary>
    private static string? DetectUserLanguage(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return null;
        var text = message.Trim();

        // Signal 1: specifically Vietnamese letters (ă, â, ê, ô, ơ, ư, đ).
        int viSignals = 0;
        int totalLetters = 0;
        foreach (var ch in text)
        {
            if (!char.IsLetter(ch)) continue;
            totalLetters++;
            if (ch == 'đ' || ch == 'Đ' ||
                ch == 'ă' || ch == 'Ă' || ch == 'â' || ch == 'Â' ||
                ch == 'ê' || ch == 'Ê' || ch == 'ô' || ch == 'Ô' ||
                ch == 'ơ' || ch == 'Ơ' || ch == 'ư' || ch == 'Ư')
            {
                viSignals++;
            }
        }
        if (totalLetters == 0) return null;
        // >5% letters are Vietnamese-specific → very likely Vietnamese
        if (viSignals * 20 >= totalLetters) return "vi";

        // Signal 2: Vietnamese keywords (lowercase match, substring OK).
        var lower = text.ToLowerInvariant();
        string[] viKeywords = { "là", "gì", "của", "cho", "tôi", "mình", "về", "với", "không", "được", "có", "một", "những", "này", "kể", "về" };
        int viHits = 0;
        foreach (var kw in viKeywords)
        {
            if (lower.Contains(kw, StringComparison.Ordinal)) viHits++;
        }
        if (viHits >= 3) return "vi";

        // Signal 3: English-dominant (≥70% tokens are pure ASCII letters ≥3 chars).
        var tokens = text.Split(new[] { ' ', '\t', '.', ',', '?', '!', ';', ':' }, StringSplitOptions.RemoveEmptyEntries);
        int engHits = 0, engCandidates = 0;
        foreach (var t in tokens)
        {
            var tc = t.Trim();
            if (tc.Length < 3) continue;
            engCandidates++;
            bool allAsciiLetters = true;
            foreach (var c in tc)
            {
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))) { allAsciiLetters = false; break; }
            }
            if (allAsciiLetters) engHits++;
        }
        if (engCandidates >= 2 && engHits * 10 >= engCandidates * 7) return "en";

        return null;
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

    /// <summary>
    /// V-034: chỉ dùng lại session của CHÍNH traveler này. SessionId của người khác (IDOR —
    /// lộ 10 tin gần nhất qua prompt + ghi vào lịch sử họ) hoặc không tồn tại (trước đây
    /// Create mà không lưu ⇒ lỗi FK khi ghi message) ⇒ tạo session mới.
    /// </summary>
    private async Task<ChatSession> GetOrCreateOwnSessionAsync(
        Guid? sessionId, Guid? checkpointId, CancellationToken ct)
    {
        if (sessionId.HasValue)
        {
            var existing = await _sessions.GetByIdAsync(sessionId.Value, ct);
            if (existing != null && existing.TravelerId == CurrentTraveler.Id) return existing;
        }
        var session = ChatSession.Create(CurrentTraveler.Id, checkpointId);
        await _sessions.CreateAsync(session, ct);
        return session;
    }

    /// <summary>V26: khách bị đếm theo IP, chủ búp bê miễn trừ. Trả ipHash đã trừ lượt (để hoàn khi lỗi).</summary>
    private async Task<string?> ConsumeGuestQuotaAsync(CancellationToken ct)
    {
        var ipHash = HashClientIp();
        if (ipHash == null || await _quota.IsOwnerAsync(CurrentTraveler.Id, ct)) return null;
        await _quota.TryConsumeAsync(ipHash, ct);
        return ipHash;
    }

    [HttpPost("chat/message")]
    public async Task<IActionResult> SendMessage(
        [FromBody] SendChatMessageRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ValidationException("Message cannot be empty");

        await ConsumeGuestQuotaAsync(ct);

        var language = ResolveUserLanguage(request.Message, request.Language);

        // 1. Get or create session
        var session = await GetOrCreateOwnSessionAsync(request.SessionId, request.CurrentCheckpointId, ct);

        // 2. Build context
        var ctx = new ChatPromptContext(
            UserMessage: request.Message,
            Language: language,
            GpsLat: request.GpsLat,
            GpsLon: request.GpsLon,
            CurrentCheckpointId: request.CurrentCheckpointId
        )
        {
            PersonaName = await ResolvePersonaNameAsync(request.DollProductId, ct),
            ToolsAvailable = _provider.SupportsToolCalling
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
            Temperature: 0.5
        ), ct);

        // 6. Execute tool calls if any
        var invokedTools = new List<string>();
        var kbTopics = new List<string>();
        string finalContent;
        if (firstResp.ToolCalls.Count > 0 && supportsTools)
        {
            // V-035: API kiểu OpenAI bắt buộc message assistant có tool_calls trước message "tool".
            messages.Add(new ChatMessage("assistant", firstResp.Content, ToolCalls: firstResp.ToolCalls));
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
                Temperature: 0.5
            ), ct);
            finalContent = secondResp.Content;
        }
        else
        {
            finalContent = firstResp.Content;
        }

        // 8. Sanitize + parse tags
        finalContent = StripHtmlTags(finalContent);
        // Làm sạch định dạng trên toàn văn bản (sau strip HTML, trước parse action tags).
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

        // V-033: quota PHẢI chạy trước khi set SSE header — để middleware còn ghi được
        // 403 GUEST_LIMIT_REACHED dạng JSON (trước đây stream không bị đếm lượt).
        var consumedIpHash = await ConsumeGuestQuotaAsync(ct);

        var language = ResolveUserLanguage(request.Message, request.Language);

        // SSE headers — phải set TRƯỚC khi ghi response body.
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no"; // disable proxy buffering

        // 1. Session
        var session = await GetOrCreateOwnSessionAsync(request.SessionId, request.CurrentCheckpointId, ct);

        // 2. Context + history
        var ctx = new ChatPromptContext(
            UserMessage: request.Message,
            Language: language,
            GpsLat: request.GpsLat,
            GpsLon: request.GpsLon,
            CurrentCheckpointId: request.CurrentCheckpointId)
        {
            PersonaName = await ResolvePersonaNameAsync(request.DollProductId, ct),
            ToolsAvailable = _provider.SupportsToolCalling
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

        var invokedTools = new List<string>();
        IReadOnlyList<ChatMessage> messagesForStream = messages;
        var totalPrompt = 0;
        var totalCompletion = 0;
        string finalProvider = _provider.Name;

        // 3. Non-streaming call để quyết định tool — CHỈ khi provider hỗ trợ tool.
        // V-032: trước đây luôn gọi, rồi vứt kết quả khi không có tool call ⇒ mỗi tin nhắn
        // tốn 2 lần LLM (latency + chi phí ~x2).
        // ponytail: provider có tool vẫn gọi 2 lần; parse tool_calls ngay trong stream nếu cần nhanh hơn.
        if (_provider.SupportsToolCalling)
        {
            var firstResp = await _provider.CompleteAsync(new ChatCompletionRequest(
                SystemPrompt: systemPrompt,
                Messages: messages,
                Tools: ToolDefinitions.All,
                Model: "",
                MaxTokens: 800,
                Temperature: 0.5
            ), ct);
            totalPrompt = firstResp.PromptTokens;
            totalCompletion = firstResp.CompletionTokens;
            finalProvider = firstResp.ProviderName;

            if (firstResp.ToolCalls.Count > 0)
            {
                // V-035: message assistant có tool_calls phải đứng trước các message "tool".
                var withTools = new List<ChatMessage>(messages)
                {
                    new("assistant", firstResp.Content, ToolCalls: firstResp.ToolCalls)
                };
                foreach (var call in firstResp.ToolCalls)
                {
                    invokedTools.Add(call.Name);
                    var result = await _toolExecutor.ExecuteAsync(call.Name, call.ArgumentsJson, language, ct);
                    withTools.Add(new ChatMessage(
                        Role: "tool",
                        Content: JsonSerializer.Serialize(result),
                        ToolCallId: call.Id,
                        ToolName: call.Name));
                }
                messagesForStream = withTools;
            }
        }

        // 4. Stream the final response (câu trả lời thực sự)
        var contentBuffer = new StringBuilder();
        bool streamOk = true;
        string? streamError = null;

        try
        {
            // M3.x dùng ~150-300 token cho reasoning; để lại 1200+ cho content.
            // Temperature 0.5 thay vì 0.7 — ít lang man, trả lời nhanh hơn.
            // V-32.13a: per-chunk post-processor (RunCheapPasses). Tại sao per-chunk:
            //   1) Fix "all at once" UX — user thấy text đã clean ngay khi stream về, không đợi
            //      `corrected_content` event ở cuối stream rồi snap-to-full.
            //   2) Fix markdown leak trong stream — `###`, `**`, `---` markers stripped inline,
            //      không còn hiện literal vì đã được Pass -1 normalize.
            var rawBuffer = new StringBuilder();           // accumulates raw LLM output
            var cleanBuffer = new StringBuilder();         // tracks last sent cleaned version
            await foreach (var chunk in _provider.CompleteStreamAsync(new ChatCompletionRequest(
                SystemPrompt: systemPrompt,
                Messages: messagesForStream,
                Tools: null,
                Model: "",
                // V-32.36: giảm 1200 → 600 để accelerate LLM first-byte latency. Story mode
                // dùng persona rule 2 limit (300-500 từ → ~600-800 tokens). 600 budget
                // cut khi content đạt 350-word CapLength V-32.31. Trade-off: câu chuyện
                // dài sẽ bị mid-truncation trước khi CapLength fire.
                ReasoningEffort: null, // V-32.13b: MiniMax provider dùng default "minimal".
                MaxTokens: 600,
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
                        // Per-chunk cheap pass: append raw → RunCheapPasses → diff sent.
                        rawBuffer.Append(chunk.Delta);
                        var cleanedNow = _postProcessor.RunCheapPasses(rawBuffer.ToString());
                        // V-32.32: per-chunk diff with rewrite support.
                        // Old logic only handled append-only diff (clamp commonLen to min length).
                        // When post-processor REWRITES mid-text (e.g. V-32.31 CollapseHashSpace
                        // '# # #' → '###', SoftenAllCapsBody, CamelCaseBoundary 'HàNội' →
                        // 'Hà Nội'), the rewrite happens earlier in the string than the
                        // common-prefix boundary, so Substring(commonLen) drops the rewrite on
                        // the floor and frontend keeps showing stale chunks.
                        // Fix: detect non-append rewrites and emit a 'content_replace' SSE
                        // event with explicit {startIndex, removeLen, newText} so frontend can
                        // splice the corrected suffix in place. Pure-append cases still emit
                        // 'content' with delta as before.
                        var prevClean = cleanBuffer.ToString();
                        if (!string.Equals(cleanedNow, prevClean, StringComparison.Ordinal))
                        {
                            int commonLen = 0;
                            int minLen = Math.Min(prevClean.Length, cleanedNow.Length);
                            while (commonLen < minLen
                                   && prevClean[commonLen] == cleanedNow[commonLen])
                                commonLen++;
                            if (commonLen == prevClean.Length)
                            {
                                // Append-only — emit delta suffix.
                                var appendDelta = cleanedNow.Substring(commonLen);
                                if (appendDelta.Length > 0)
                                    await WriteSseEvent("content", new { delta = appendDelta });
                            }
                            else
                            {
                                // Rewrite at or before prevClean prefix boundary — emit
                                // replace event so frontend splices in place.
                                int removeLen = prevClean.Length - commonLen;
                                string newSuffix = cleanedNow.Substring(commonLen);
                                await WriteSseEvent("content_replace", new
                                {
                                    startIndex = commonLen,
                                    removeLen = removeLen,
                                    newText = newSuffix
                                });
                            }
                        }
                        cleanBuffer.Clear();
                        cleanBuffer.Append(cleanedNow);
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
            // V-033: LLM lỗi ⇒ hoàn lượt (khách không mất câu hỏi vì lỗi hệ thống).
            if (consumedIpHash != null) await _quota.RefundAsync(consumedIpHash, CancellationToken.None);
            // Không lưu message, đóng stream.
            await Response.Body.FlushAsync();
            return;
        }

        // 5. Post-process: strip thinking tags + parse action tags
        var finalContent = StripHtmlTags(contentBuffer.ToString());
        // Làm sạch định dạng trên toàn văn bản (sau strip HTML, trước parse action tags).
        var (streamCorrected, streamChanged) = await _postProcessor.CorrectAsync(finalContent, ct);
        var tags = ActionTagRegex.Matches(streamCorrected)
            .Select(m => m.Groups[1].Value).Distinct().ToArray();

        // 6. Save messages (dùng corrected để DB khớp với FE)
        var userMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.User, request.Message);
        await _messages.CreateAsync(userMsg, ct);
        var assistantMsg = Domain.Entities.ChatMessage.Create(session.Id, MessageRole.Assistant, streamCorrected);
        await _messages.CreateAsync(assistantMsg, ct);

        _logger.LogInformation(
            "Chat stream: provider={Provider} lang={Lang} tokens={P}/{C} tools={T} postprocessed={S}",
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
    /// POST /api/v1/chat/tts — nút loa: đọc to một câu trả lời, trả MP3 (không lưu).
    /// Markdown/URL/thẻ action được bỏ trước khi gửi TTS. Rate limit 20/phút/IP (Program.cs).
    /// </summary>
    [HttpPost("chat/tts")]
    public async Task<IActionResult> TextToSpeech([FromBody] TextToSpeechRequest request, CancellationToken ct)
    {
        // Chặn trước khi chạy regex trên input lớn bất thường.
        if (request.Text is null || request.Text.Length > SpeechText.MaxChars * 4)
            throw new ValidationException("Text is empty or too long");

        var text = SpeechText.ForSpeech(request.Text);
        if (text.Length == 0) throw new ValidationException("Text is empty or too long");

        var audio = await _tts.SynthesizeAsync(text, ct);
        return File(audio, "audio/mpeg");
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