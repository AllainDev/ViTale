using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces.Services;
using Domain.Exceptions;

namespace WebApi.Controllers;

/// <summary>
/// V-32.9f — Quick-answer SSE endpoint cho accessory hot-zone taps.
/// Bypass LLM round-trip (~17s MiniMax-M2.5-highspeed) bằng cách lấy trực tiếp
/// KB row theo exact topic match, rồi stream từng char qua SSE để frontend
/// typewriter hook reveal mượt như LLM stream thật.
///
/// Format SSE: cùng schema với /chat/stream event "content" + "done".
/// Frontend dùng CÙNG SSE consumer như /chat/stream — không cần branch mới.
///
/// Usage:
///   $ curl -N 'http://localhost:5000/api/v1/chat/accessory/nonBaTam?language=vi'
///   → SSE stream: "event: content" char-by-char (30ms/char), cuối cùng "event: done".
///
/// Lý do không hardcode answers: KB row được edit qua SQL/admin → endpoint
/// tự động pick up row mới. Cite Wikipedia vi+en được enforce qua source column.
/// V-32.9h: route prefix chuẩn hoá thành `/api/v1/...` để khớp convention
/// toàn project (tất cả controllers khác đều dùng `/api/v1/...`); V-32.9f ban
/// đầu thiếu `/v1/` khiến frontend gọi `/api/v1/chat/accessory/...` → 404.
/// </summary>
[ApiController]
[Route("api/v1/chat/accessory")]
public class AccessoryQuickController : BaseController
{
    private readonly IHanoiKnowledgeService _kb;
    private readonly IChatQuotaService _quota;
    private readonly ILogger<AccessoryQuickController> _logger;

    /// <summary>
    /// Map accessory key (từ frontend `accessoryStories.ts`) → KB topic chính xác.
    /// MUST đồng bộ với `INSERT INTO hanoi_knowledge` topic names đã commit V-32.9e.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> TopicByKey = new Dictionary<string, string>
    {
        ["nonBaTam"] = "Nón ba tầm Bắc Bộ three-tier conical hat",
        ["aoTuThan"] = "Áo tứ thân Bắc Bộ four-panel traditional dress",
    };

    /// <summary>
    /// Khoảng cách giữa 2 char trong SSE stream — match MiniMax-M2.5-highspeed
    /// token cadence (~30-50ms/char). User cảm giác giống LLM thật đang gõ.
    /// </summary>
    private const int CharIntervalMs = 30;

    public AccessoryQuickController(
        IHanoiKnowledgeService kb,
        IChatQuotaService quota,
        ILogger<AccessoryQuickController> logger)
    {
        _kb = kb;
        _quota = quota;
        _logger = logger;
    }

    /// <summary>
    /// SSE stream phục vụ V-32.9 accessory hot-zone taps. Auto-final khi stream xong
    /// toàn bộ KB answer; client nhận event "done" với source metadata (optional).
    /// </summary>
    [HttpGet("{key}")]
    public async Task StreamAccessoryAnswerAsync(
        [FromRoute] string key,
        [FromQuery] string? language = null,
        CancellationToken ct = default)
    {
        if (!TopicByKey.TryGetValue(key, out var topic))
            throw new ValidationException($"Unknown accessory key: {key}. Valid: {string.Join(", ", TopicByKey.Keys)}");

        var lang = string.IsNullOrWhiteSpace(language) ? "vi" : language.ToLowerInvariant();
        if (lang != "vi" && lang != "en")
            throw new ValidationException("language must be 'vi' or 'en'");

        // 1. KB lookup (Sub-50ms từ Postgres local).
        var chunk = await _kb.GetByTopicAsync(topic, lang, ct);
        if (chunk is null)
        {
            // Fallback 404 — frontend nên fallback về /chat/stream nếu KB miss.
            Response.StatusCode = StatusCodes.Status404NotFound;
            await Response.WriteAsJsonAsync(new
            {
                error = $"No KB row for topic='{topic}' language='{lang}'"
            }, ct);
            return;
        }

        // 2. Tính 1 lượt như câu hỏi gõ tay (khách 3 / tài khoản 10 / Premium 30) — trước đây chạm mũ/áo
        //    kể chuyện không giới hạn. Gọi TRƯỚC khi mở SSE để lỗi hết lượt trả JSON (403 GUEST_LIMIT_REACHED…).
        //    Không chốt ticket: lượt giữ nguyên, không cộng ngân sách token hệ thống vì không gọi AI.
        await _quota.BeginAsync(TryGetTraveler(), ClientIpHash(), ct);

        // 3. SSE headers
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no";
        await Response.Body.FlushAsync(ct);

        _logger.LogInformation(
            "Accessory quick answer: key={Key} lang={Lang} length={Len}",
            key, lang, chunk.Answer.Length);

        // 4. Stream char-by-char (UI typewriter cadence).
        var buffer = new StringBuilder(chunk.Answer.Length);
        foreach (var ch in chunk.Answer)
        {
            if (ct.IsCancellationRequested) break;
            buffer.Append(ch);
            await WriteSseEventAsync("content", new { delta = ch.ToString() }, ct);
            // Sleep nhỏ để client typewriter cảm nhận từng ký tự.
            // KB answer ~80-150 chars × 30ms = 2.4-4.5s total reveal time.
            await Task.Delay(CharIntervalMs, ct);
        }

        // 5. Final: (corrected_content chỉ dùng ở /chat/stream khi post-processor đổi text)
        //    rồi 'done' với metadata. Skip corrected_content cho KB-direct — content đã clean.
        await WriteSseEventAsync("done", new
        {
            sessionId = (string?)null,         // accessory taps KHÔNG tạo session mới
            action = (string?)null,
            toolCalls = Array.Empty<string>(),
            source = chunk.Source,
            // Tín hiệu cho client phân biệt quick-answer vs LLM:
            quickAnswer = true,
            topic = chunk.Topic,
        }, ct);

        await Response.Body.FlushAsync(ct);
    }

    /// <summary>
    /// SSE event writer. Same format với ChatController — cùng schema `event: name\ndata: json\n\n`
    /// để frontend process giống /chat/stream mà không cần parser mới.
    /// </summary>
    private async Task WriteSseEventAsync(string eventName, object data, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(data);
        var bytes = Encoding.UTF8.GetBytes($"event: {eventName}\ndata: {json}\n\n");
        await Response.Body.WriteAsync(bytes, ct);
        await Response.Body.FlushAsync(ct);
    }
}
