using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// V32 + V-32-stuck-words — wrapper xử lý text chat LLM qua 3 lớp:
/// 1. <see cref="ChatTextNormalizer.Normalize"/>: camelCase split + 300-syllable backward check
///    (an toàn, không split "thanh" → "th anh")
/// 2. <see cref="VietnameseWordSplitter.Split"/>: forward greedy longest-match với ~1500-entry
///    curated dict (PHỦ "trongmộtconhồ", "khônghềgỉ", cụm lowercase dài mà Normalize không xử lý)
/// 3. <see cref="IChatTextSegmenter.SegmentAsync"/>: HTTP underthesea — cuối cùng, xử lý các edge
///    case dict local không cover
///
/// Khi segmenter lỗi (timeout, network) → fallback raw text + log warning. Chat KHÔNG BAO GIỜ
/// vỡ vì post-processor. Tách khỏi controller để test độc lập với HTTP/SSE.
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
    /// Trả về (Corrected, Changed). Caller dùng <c>Changed</c> để quyết định có
    /// emit <c>corrected_content</c> SSE event.
    /// </summary>
    public async Task<(string Corrected, bool Changed)> CorrectAsync(string raw, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(raw))
            return (raw ?? string.Empty, false);

        // ─────────────────────────────────────────────────────────────
        // Pass 1: ChatTextNormalizer — handles "HồGươm", "HàNội" (camelCase) + backward-check syllable.
        // ─────────────────────────────────────────────────────────────
        var pass1 = ChatTextNormalizer.Normalize(raw);

        // ─────────────────────────────────────────────────────────────
        // Pass 2: VietnameseWordSplitter — handles full-lowercase compounds missed
        // by Normalize (vd: "trongmộtconhồ", "nhàLê" sau khi camelCase đã bypass,
        // "chimóótphân", ...). Forward greedy longest-match với curated dict.
        // ─────────────────────────────────────────────────────────────
        var pass2 = VietnameseWordSplitter.Split(pass1);

        // ─────────────────────────────────────────────────────────────
        // Pass 3: IChatTextSegmenter (underthesea HTTP) — final pass cho edge case.
        //
        // QUAN TRỌNG: Không early-return khi local pass không đổi gì. underthesea có
        // thể vẫn giúp (1) re-tokenize cho "phốHàNội" mà local miss; (2) handle Vietnamese
        // contractions LLM hay output. Local pass là FAST PATH dùng dict curated;
        // underthesea là FALLBACK giải quyết phần còn lại.
        // ─────────────────────────────────────────────────────────────
        try
        {
            var result = await _segmenter.SegmentAsync(pass2, ct);
            // Defense-in-depth: nếu segmenter trả null/empty → dùng pass2 (đã có local fix).
            if (string.IsNullOrEmpty(result))
                return (pass2, !string.Equals(pass2, raw, StringComparison.Ordinal));

            var changed = !string.Equals(result, raw, StringComparison.Ordinal);
            if (changed)
                _logger.LogDebug("PostProcessor changed text: {RawLen} → {NewLen} chars", raw.Length, result.Length);
            return (result, changed);
        }
        catch (Exception ex)
        {
            // Segmenter throw — fallback raw text. Chat KHÔNG BAO GIỜ vỡ.
            _logger.LogWarning(ex, "Segmenter call failed; using locally-corrected text (length {Len})", pass2.Length);
            return (pass2, !string.Equals(pass2, raw, StringComparison.Ordinal));
        }
    }
}
