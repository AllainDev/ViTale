using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// V32: wrapper cho <see cref="IChatTextSegmenter"/>. Đảm bảo segmenter lỗi
/// KHÔNG bao giờ làm gãy chat — fallback về raw text và log warning với context.
/// Tách khỏi controller để test được độc lập với HTTP/SSE.
/// </summary>
public class ChatTextPostProcessor
{
    private readonly IChatTextSegmenter _segmenter;
    private readonly ILogger<ChatTextPostProcessor> _logger;

    public ChatTextPostProcessor(IChatTextSegmenter segmenter, ILogger<ChatTextPostProcessor> logger)
    {
        _segmenter = segmenter;
        _logger = logger;
    }

    /// <summary>
    /// Trả về (Corrected, Changed). Nếu segmenter throw, trả về null/empty, hoặc
    /// trả về CHÍNH input (no-op) thì <c>Corrected = raw</c> và <c>Changed = false</c>.
    /// Caller dùng <c>Changed</c> để quyết định có emit <c>corrected_content</c> SSE event.
    /// </summary>
    public async Task<(string Corrected, bool Changed)> CorrectAsync(string raw, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(raw))
            return (raw ?? string.Empty, false);

        try
        {
            var result = await _segmenter.SegmentAsync(raw, ct);
            // UndertheseaSegmenter đã graceful fallback (catch all → return input).
            // Đây là defense-in-depth: nếu ai đó wrap khác không graceful.
            if (string.IsNullOrEmpty(result))
                return (raw, false);
            var changed = !string.Equals(result, raw, StringComparison.Ordinal);
            if (changed)
                _logger.LogDebug("Segmenter changed text: {RawLen} → {NewLen} chars", raw.Length, result.Length);
            return (result, changed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Segmenter call failed; using raw text (length {Len})", raw.Length);
            return (raw, false);
        }
    }
}
