using System.Text;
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
        // Pass -1 (V-32.9e): strip whole-response bold wrap.
        //
        // Vấn đề: một số LLM (đặc biệt khi system prompt dùng nhiều `**...**` để
        // nhấn mạnh rule) wrap TOÀN BỘ response bằng `**...**` 1 cặp duy nhất.
        // Markdown renderer hiển thị full-bold → khó đọc, lạc visual. Heuristic:
        // nếu raw text bắt đầu bằng `**` VÀ kết thúc bằng `**` VÀ không có cặp
        // `**` nào khác bên trong → strip cặp ngoài. Nếu có `**` phía trong (inner
        // emphasis) → giữ nguyên — chắc chắn là intentional formatting của LLM.
        // ─────────────────────────────────────────────────────────────
        var passMinus1 = StripWholeResponseBold(raw);

        // ─────────────────────────────────────────────────────────────
        // Pass 0 (V-32.8e): strip English reasoning prologue.
        //
        // Vấn đề: MiniMax-M2.5-highspeed (và một số model reasoning-enabled) thỉnh
        // thoảng spill "thinking aloud" bằng tiếng Anh vào content stream thay vì
        // dùng field `reasoning_content` riêng. Kết quả: chatbot trả response bắt đầu
        // bằng "The user is asking about... Looking at my rules... I should..."
        // bằng tiếng Anh, sau đó mới chuyển sang tiếng Việt. UX rất khó chịu.
        //
        // Pass này phát hiện & strip các đoạn paragraph tiếng Anh đầu response, giữ lại
        // từ paragraph VIẾT ĐẦU TIÊN CÓ CHỨA chữ cái tiếng Việt với dấu thanh/dấu mũ.
        // Nếu cả response toàn English (không tìm thấy VI paragraph) → giữ nguyên.
        // ─────────────────────────────────────────────────────────────
        var pass0 = StripEnglishReasoningPrologue(passMinus1);

        // ─────────────────────────────────────────────────────────────
        // Pass 1: ChatTextNormalizer — handles "HồGươm", "HàNội" (camelCase) + backward-check syllable.
        // ─────────────────────────────────────────────────────────────
        var pass1 = ChatTextNormalizer.Normalize(pass0);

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
        //
        // V-32.8f: Safety check — nếu segmenter làm text XẤU đi (pass3 stuck-word count
        // > pass2 * 1.5) → fallback về pass2. Đã thấy trường hợp segmenter chèn Chinese
        // chars, `# # # thay vì ## thay vì ###, "T rong" thay vì "Trong", v.v.
        // ─────────────────────────────────────────────────────────────
        try
        {
            var result = await _segmenter.SegmentAsync(pass2, ct);
            // Defense-in-depth: nếu segmenter trả null/empty → dùng pass2 (đã có local fix).
            if (string.IsNullOrEmpty(result))
                return (pass2, !string.Equals(pass2, raw, StringComparison.Ordinal));

            // V-32.8f: stuck-word quality gate
            int pass2StuckCount = CountStuckWords(pass2);
            int pass3StuckCount = CountStuckWords(result);
            if (pass2StuckCount > 0 && pass3StuckCount > pass2StuckCount * 1.5)
            {
                _logger.LogWarning(
                    "Segmenter output introduced MORE stuck words ({S3} vs {S2} in pass2); falling back to pass2",
                    pass3StuckCount, pass2StuckCount);
                return (pass2, !string.Equals(pass2, raw, StringComparison.Ordinal));
            }

            var changed = !string.Equals(result, raw, StringComparison.Ordinal);
            if (changed)
                _logger.LogDebug("PostProcessor changed text: {RawLen} → {NewLen} chars (stuck: {S2}→{S3})",
                    raw.Length, result.Length, pass2StuckCount, pass3StuckCount);
            return (result, changed);
        }
        catch (Exception ex)
        {
            // Segmenter throw — fallback raw text. Chat KHÔNG BAO GIỜ vờ.
            _logger.LogWarning(ex, "Segmenter call failed; using locally-corrected text (length {Len})", pass2.Length);
            return (pass2, !string.Equals(pass2, raw, StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// V-32.8f: Heuristic count of stuck-word patterns trong text. Các pattern này
    /// thường do LLM BPE-tokenization giữa tiếng Việt liền từ lowercase. Pass 3
    /// (HTTP segmenter) có thể VÔ TÌNH tạo thêm stuck words qua regex re-collapse
    /// markdown (vd `## #` từ `# #`), chèn CJK chars lạ, hoặc split token vốn
    /// đã clean.
    ///
    /// <para>Patterns được tính:
    /// <list type="bullet">
    ///   <item>Lowercase letter + space + lowercase letter (vd "T rong", "phở h á")</item>
    ///   <item>Markdown header bị double: `## #`, `# # #`, `### #`, v.v.</item>
    ///   <item>Bullet bị hỏng: `**-**` hoặc `-**` (split bold mở/đóng)</item>
    /// </list></para>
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

    /// <summary>
    /// V-32.8e: Strip English reasoning prologue.
    ///
    /// <para>Một số LLM (đặc biệt MiniMax-M2.5-highspeed, M3.x) thỉnh thoảng sinh
    /// reasoning aloud bằng tiếng Anh trong response, ví dụ: "The user is asking
    /// about X. Let me think... I should politely decline..." trước khi vào
    /// câu trả lời thật sự bằng tiếng Việt. Pattern này gây UX khó chịu vì
    /// user thấy pop-in 1 đoạn English rồi mới chuyển sang VI.</para>
    ///
    /// <para>Heuristic: split content thành paragraphs (theo \n\n); tìm paragraph
    /// ĐẦU TIÊN có tỷ lệ chữ cái Việt (ă â ê ô ơ ư đ) ≥ threshold; drop tất cả
    /// paragraphs phía trước. Nếu cả response không có paragraph VI → trả raw
    /// (giữ nguyên — coi như response đã là English thật).</para>
    /// </summary>
    private const string VietnameseDiacriticLetters = "ăâêôơưđĂÂÊÔƠƯĐ";
    private const double VietnameseLetterThreshold = 0.08; // 8% letters must be Vietnamese for paragraph to count as VI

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
        if (totalLetters < 8) return false;  // too few letters to decide; treat as inconclusive
        return (double)viLetters / totalLetters >= VietnameseLetterThreshold;
    }

    private static string StripEnglishReasoningPrologue(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;

        // Split into paragraphs by \n\n (canonical), \r\n\r\n, or single \n breaks.
        // Keep original separator to preserve whitespace.
        var paragraphs = raw.Split(new[] { "\n\n", "\r\n\r\n" }, StringSplitOptions.None);
        if (paragraphs.Length <= 1) return raw;

        // Find first paragraph that looks Vietnamese.
        int firstViIdx = -1;
        for (int i = 0; i < paragraphs.Length; i++)
        {
            if (IsPredominantlyVietnamese(paragraphs[i].Trim()))
            {
                firstViIdx = i;
                break;
            }
        }

        // No Vietnamese found at all → keep entire response (probably English answer).
        if (firstViIdx <= 0) return raw;

        // Drop English paragraphs before first VI one.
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

    /// <summary>
    /// V-32.9e: Detect và strip single-wrap `**...**` bao trùm toàn response.
    ///
    /// Điều kiện unwrap:
    /// <list type="number">
    ///   <item>raw.StartsWith("**") VÀ raw.EndsWith("**") (1 cặp ngoài).</item>
    ///   <item>Bên trong raw (raw[2..length-4]) KHÔNG có cặp `**` nào khác.</item>
    /// </list>
    ///
    /// Nếu có `**` phía trong → không unwrap (LLM đang dùng bold cho emphasis nhiều chỗ,
    /// wrap cả ngoài là cố ý). Nếu wrap mà bên trong rỗng → không unwrap (raw trở về gốc
    /// thay vì string.Empty gây crash UX).
    /// </summary>
    private static string StripWholeResponseBold(string raw)
    {
        if (raw.Length < 4) return raw;
        if (!raw.StartsWith("**", StringComparison.Ordinal)) return raw;
        if (!raw.EndsWith("**", StringComparison.Ordinal)) return raw;
        // Cặp ngoài xác nhận. Kiểm tra xem có cặp `**` nào khác bên trong không.
        var inner = raw.Substring(2, raw.Length - 4);
        if (inner.Length == 0) return raw;
        int idx = 0;
        bool innerHasMarker = false;
        while ((idx = inner.IndexOf("**", idx, StringComparison.Ordinal)) >= 0)
        {
            innerHasMarker = true;
            break;
        }
        if (innerHasMarker) return raw; // LLM có inner emphasis → giữ wrap ngoài
        return inner;
    }
}
