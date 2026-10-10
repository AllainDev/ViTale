using System.Text;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// V32 + V-32-stuck-words + V-32.13a — wrapper xử lý text chat LLM.
/// <para>
/// Cấu trúc tách làm hai phần:
/// <list type="bullet">
///   <item><b>Cheap passes</b> (-1, 0, 1, 2): regex/string ops, đồng bộ, không cần IO. Chạy
///         per-chunk trong SSE stream loop để user thấy text đã clean ngay khi LLM stream
///         về — fix V-32.13a "all at once" + "markdown leak" do trước đây chỉ chạy 1 lần
///         cuối stream.</item>
///   <item><b>Segmenter pass</b> (3): HTTP underthesea, async, expensive. Chỉ chạy 1 lần
///         cuối stream trong <c>CorrectAsync</c> để cung cấp <c>corrected_content</c> event.</item>
/// </list>
/// Khi segmenter lỗi → fallback raw text + log warning. Chat KHÔNG BAO GIỜ vỡ vì post-processor.
/// Tách khỏi controller để test độc lập với HTTP/SSE.
/// </para>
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
    /// V-32.13a: Cheap passes (-1, 0, 1, 2) — chạy per-chunk trong SSE stream loop để user
    /// thấy text đã clean ngay khi LLM stream về (không phải đợi <c>corrected_content</c> ở cuối
    /// stream → gây "all at once").
    ///
    /// <para>Passes:
    /// <list type="number">
    ///   <item><b>-1</b> <see cref="StripWholeResponseBold"/>: chỉ fire khi raw bắt đầu + kết
    ///         thúc bằng <c>**</c> và inner không có cặp <c>**</c> nào — không ảnh hưởng chunk nhỏ.</item>
    ///   <item><b>0</b> <see cref="StripEnglishReasoningPrologue"/>: chỉ fire khi có ≥2
    ///         paragraphs và đoạn đầu là English.</item>
    ///   <item><b>1</b> <see cref="ChatTextNormalizer.Normalize"/>: camelCase + 300-syllable dict.</item>
    ///   <item><b>2</b> <see cref="VietnameseWordSplitter.Split"/>: forward greedy word split.</item>
    /// </list></para>
    /// </summary>
    public string RunCheapPasses(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        var passMinus1 = StripWholeResponseBold(raw);
        var pass0 = StripEnglishReasoningPrologue(passMinus1);
        var pass0a = GlueEnglishSplitWords(pass0); // V-32.30: glue EN BPE splits FIRST
        var pass1 = ChatTextNormalizer.Normalize(pass0a); // VI-specific normalizer runs on glued EN words
        var pass2 = VietnameseWordSplitter.Split(pass1);
        // V-32.13a: Pass 2.5 — glue Capitalized-Split words (LLM BPE tokenization đôi khi
        // tách "Trong" → "T rong" do token "T" và " rong" được emit riêng. Pattern detect:
        // UPPERCASE letter + space + lowercase word ≥2 chars → join lại. Idempotent + safe.
        var pass2_5 = GlueCapitalizedSplitWords(pass2);
        // V-32.30: Pass 2.6 — second EN glue pass after VI passes may have re-broken words.
        var pass2_6 = GlueEnglishSplitWords(pass2_5);
        return pass2_6;
    }

    /// <summary>
    /// V-32.13a (V-23c followup): glue UPPERCASE+space+lowercase that LLM BPE tokenization
    /// sometimes splits — "Trong" → "T rong", "Đánh" → "Đ ánh", "Nghe" → "N ghe". Pattern
    /// <c>\b([A-ZÀ-Ỹ])\s+([a-zà-ỹ]{2,})</c> matches the broken form; replace with <c>$1$2</c>.
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex CapitalSplitPattern =
        new(@"\b([A-ZÀ-Ỹ])\s+([a-zà-ỹ]{2,})", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static string GlueCapitalizedSplitWords(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        return CapitalSplitPattern.Replace(raw, "$1$2");
    }

    /// <summary>
    /// V-32.30: Glue EN BPE lowercase splits. LLM sometimes emits chunks of 1-3 chars
    /// separated by spaces — "le gen dary" (should be "legendary"), "res tau rants"
    /// (should be "restaurants"), "tucke d a way" (should be "tucked away"). The
    /// pattern matches chains of 3+ consecutive 1-3 char lowercase words separated by
    /// single spaces, joins them into one token. Repeats up to 3 iterations to
    /// handle 4+ chunk splits like "le gen d ary" → "legendary". Idempotent: if
    /// no match in a pass, the next iteration finds no change either.
    /// <para>
    /// Scope: only operates on lowercase ASCII letters [a-z], so Vietnamese text
    /// (with diacritics ăâêôơưđ) is NEVER touched — safe to apply globally.
    /// </para>
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex EnBpeChainPattern =
        new(@"\b([a-z]{1,3})\s+([a-z]{1,3})\s+([a-z]{1,3})(?:\s+([a-z]{1,3}))?\b",
            System.Text.RegularExpressions.RegexOptions.Compiled);

    private static string GlueEnglishSplitWords(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        var current = raw;
        // Iterate to handle longer chains: each pass glues 3-4 chunks; if the result
        // still contains 3+ chained short words, run again.
        for (int i = 0; i < 5; i++)
        {
            var next = EnBpeChainPattern.Replace(current, m =>
            {
                var combined = m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value;
                if (m.Groups[4].Success) combined += m.Groups[4].Value;
                return combined;
            });
            if (next == current) break; // idempotent — no more changes
            current = next;
        }
        return current;
    }

    /// <summary>
    /// Trả về (Corrected, Changed). Caller dùng <c>Changed</c> để quyết định emit
    /// <c>corrected_content</c> SSE event ở cuối stream.
    /// </summary>
    public async Task<(string Corrected, bool Changed)> CorrectAsync(string raw, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(raw))
            return (raw ?? string.Empty, false);

        // Cheap passes (-1, 0, 1, 2) — sync, nhanh. Có thể chạy per-chunk ở SSE stream.
        var cheap = RunCheapPasses(raw);

        // Pass 3: segmenter HTTP — chỉ chạy cuối stream.
        try
        {
            var result = await _segmenter.SegmentAsync(cheap, ct);
            if (string.IsNullOrEmpty(result))
                return (cheap, !string.Equals(cheap, raw, StringComparison.Ordinal));

            int cheapStuckCount = CountStuckWords(cheap);
            int segStuckCount = CountStuckWords(result);
            if (cheapStuckCount > 0 && segStuckCount > cheapStuckCount * 1.5)
            {
                _logger.LogWarning(
                    "Segmenter output introduced MORE stuck words ({S3} vs {S2} in cheap); falling back to cheap",
                    segStuckCount, cheapStuckCount);
                return (cheap, !string.Equals(cheap, raw, StringComparison.Ordinal));
            }

            var changed = !string.Equals(result, raw, StringComparison.Ordinal);
            if (changed)
            {
                _logger.LogDebug("PostProcessor changed text: {RawLen} → {NewLen} chars (stuck: {S2}→{S3})",
                    raw.Length, result.Length, cheapStuckCount, segStuckCount);
            }
            return (result, changed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Segmenter call failed; using cheap-corrected text (length {Len})", cheap.Length);
            return (cheap, !string.Equals(cheap, raw, StringComparison.Ordinal));
        }
    }

    // ─────────────── Stuck-word counting helpers (unchanged) ───────────────

    /// <summary>
    /// V-32.8f: Heuristic count of stuck-word patterns trong text. Các pattern này thường do
    /// LLM BPE-tokenization giữa tiếng Việt liền từ lowercase. Pass 3 (HTTP segmenter) có thể
    /// VÔ TÌNH tạo thêm stuck words qua regex re-collapse markdown (vd <c>## #</c> từ <c># #</c>),
    /// chèn CJK chars lạ, hoặc split token vốn đã clean.
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex StuckLowerLower =
        new(@"[a-zà-ỹ]\s[a-zà-ỹ]{1,4}\b(?=\s|$)", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex StuckHeader =
        new(@"#{2,}\s+#{1,}", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex StuckBullet =
        new(@"\*{1,2}-\*", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex StuckBoldSplit =
        new(@"\*\s\*", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static int CountStuckWords(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        int count = 0;
        count += StuckLowerLower.Matches(text).Count;
        count += StuckHeader.Matches(text).Count;
        count += StuckBullet.Matches(text).Count;
        count += StuckBoldSplit.Matches(text).Count;
        return count;
    }

    // ─────────────── Pass 0 helper ───────────────

    /// <summary>
    /// V-32.8e: Strip English reasoning prologue. Một số LLM (đặc biệt MiniMax-M2.5-highspeed,
    /// M3.x) thỉnh thoảng sinh reasoning aloud bằng tiếng Anh trong response (vd
    /// "The user is asking about X. Let me think... I should politely decline...") trước khi vào
    /// câu trả lời thật sự bằng tiếng Việt. UX rất khó chịu. Heuristic: split content thành
    /// paragraphs (theo \n\n); tìm paragraph ĐẦU TIÊN có tỷ lệ chữ cái Việt (ă â ê ô ơ ư đ) ≥
    /// threshold; drop tất cả paragraphs phía trước.
    /// </summary>
    private const string VietnameseDiacriticLetters = "ăâêôơưđĂÂÊÔƠƯĐ";
    private const double VietnameseLetterThreshold = 0.08; // 8% letters must be VI for paragraph to count

    private static bool IsPredominantlyVietnamese(string paragraph)
    {
        if (string.IsNullOrWhiteSpace(paragraph)) return false;
        int viLetters = 0;
        int totalLetters = 0;
        foreach (var ch in paragraph)
        {
            if (!char.IsLetter(ch)) continue;
            totalLetters++;
            if (VietnameseDiacriticLetters.IndexOf(ch) >= 0) viLetters++;
        }
        if (totalLetters < 8) return false;
        return (double)viLetters / totalLetters >= VietnameseLetterThreshold;
    }

    private static string StripEnglishReasoningPrologue(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        var paragraphs = raw.Split(new[] { "\n\n", "\r\n\r\n" }, StringSplitOptions.None);
        if (paragraphs.Length <= 1) return raw;

        int firstViIdx = -1;
        for (int i = 0; i < paragraphs.Length; i++)
        {
            if (IsPredominantlyVietnamese(paragraphs[i].Trim()))
            {
                firstViIdx = i;
                break;
            }
        }
        if (firstViIdx <= 0) return raw;

        var kept = new StringBuilder(raw.Length);
        for (int i = firstViIdx; i < paragraphs.Length; i++)
        {
            if (i > firstViIdx) kept.Append("\n\n");
            kept.Append(paragraphs[i]);
        }
        var cleaned = kept.ToString().TrimStart();
        if (cleaned.Length == 0) return raw;
        return cleaned;
    }

    // ─────────────── Pass -1 helper ───────────────

    /// <summary>
    /// V-32.9e: Detect và strip single-wrap `**...**` bao trùm toàn response.
    /// Điều kiện unwrap: raw.StartsWith("**") AND raw.EndsWith("**") AND inner không có cặp
    /// `**` nào khác. Nếu có `**` phía trong → không unwrap (LLM đang dùng bold cho emphasis
    /// nhiều chỗ, wrap cả ngoài là cố ý).
    /// </summary>
    private static string StripWholeResponseBold(string raw)
    {
        if (raw.Length < 4) return raw;
        if (!raw.StartsWith("**", StringComparison.Ordinal)) return raw;
        if (!raw.EndsWith("**", StringComparison.Ordinal)) return raw;
        var inner = raw.Substring(2, raw.Length - 4);
        if (inner.Length == 0) return raw;
        int idx = 0;
        bool innerHasMarker = false;
        while ((idx = inner.IndexOf("**", idx, StringComparison.Ordinal)) >= 0)
        {
            innerHasMarker = true;
            break;
        }
        if (innerHasMarker) return raw;
        return inner;
    }
}
