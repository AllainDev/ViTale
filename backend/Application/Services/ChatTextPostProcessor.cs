using System.Text;

namespace Application.Services;

/// <summary>
/// Làm sạch định dạng text chat LLM bằng regex/string ops (đồng bộ, không IO). Chạy per-chunk
/// trong SSE stream loop để user thấy text đã sạch ngay khi stream về (V-32.13a).
/// Segmenter underthesea đã gỡ hẳn ở V-039; các pass "sửa chữ" đã bỏ ở V-040.
/// </summary>
public class ChatTextPostProcessor
{

    /// <summary>
    /// V-32.13a: Cheap passes — chạy per-chunk trong SSE stream loop để user thấy text đã
    /// clean ngay khi LLM stream về.
    ///
    /// <para>V-040/V-037: BỎ toàn bộ pass sửa chữ (GlueEnglishSplitWords, ChatTextNormalizer,
    /// VietnameseWordSplitter, GlueCapitalizedSplitWords, BpeViFallbackSplit). Chúng được viết
    /// để vá chữ dính do server tự xoá dấu cách (V-031). Đo trên 15 câu trả lời thật sau V-031:
    /// sửa đúng 1 chỗ, làm hỏng ~100 chỗ ("Theo" → "T heo", "TripAdvisor" → "Trip Advisor",
    /// "if you can" → "ifyoucan", "Hanoi" → "Ha noi", link TripAdvisor gãy). Chỉ giữ pass
    /// định dạng.</para>
    /// </summary>
    public string RunCheapPasses(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        var text = StripWholeResponseBold(raw);
        text = StripEnglishReasoningPrologue(text);
        // V-32.31: soften ≥5 từ ALL CAPS liên tiếp ở thân bài (story mode hay "hét").
        text = SoftenAllCapsBody(text);
        // V-32.34: `--- Bối cảnh:` giữa đoạn ⇒ ngắt đoạn (markdown chỉ render `---` đầu dòng).
        text = CollapseMidParagraphDashSeparator(text);
        // V-32.35: bỏ marker `#`/`##` đầu dòng (prompt cấm header, đây là lưới an toàn).
        text = StripLineStartHashHeaders(text);
        // V-32.31: cắt ở MaxResponseWords trên ranh giới câu.
        return CapLength(text, MaxResponseWords);
    }

    /// <summary>
    /// V-32.31: Maximum words for chat response. Persona rule 2 says 100-180 for simple
    /// questions, 200-400 for storytelling. Default cap 350 stays within storytelling limit
    /// but rejects 600+ word essays.
    /// </summary>
    private const int MaxResponseWords = 350;

    /// <summary>
    /// V-32.31: Convert sequences of ≥5 consecutive ALL-CAPS words in body text to Title
    /// Case. Excludes:
    ///   - First paragraph (likely an intentional H1/title) — body starts after \n\n.
    ///   - Body without any VI diacritics (ĂÂÊÔƠƯĐ) — likely pure ASCII technical text
    ///     like "THE SYSTEM USES LLM3 API TO PROCESS…" where acronyms are intentional.
    ///     Without this guard we would mangle acronyms/technical text into garbled
    ///     Title Case. VI diacritics only appear in story-mode emphasis (storytelling
    ///     dramatic text in Vietnamese).
    ///   - Words with digits (LLM3, API3, M3) — technical identifiers.
    ///
    /// Pattern: detect blocks of ≥5 ALL-CAPS letters (Unicode \p{Lu}) with whitespace
    /// or end-of-string between them.
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex AllCapsBlockPattern =
        new(@"(?:(?<word>\p{Lu}{2,})(?:\s+|$)){5,}",
            System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Vietnamese-specific uppercase diacritics used as VI-body marker.</summary>
    private const string VietnameseUpperDiacritics = "ĂÂÊÔƠƯĐ";

    private static bool BodyHasVietnameseDiacritics(string body)
    {
        if (string.IsNullOrEmpty(body)) return false;
        foreach (var ch in body)
        {
            if (VietnameseUpperDiacritics.IndexOf(ch) >= 0) return true;
        }
        return false;
    }

    private static string SoftenAllCapsBody(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        // Preserve first paragraph (likely intentional title) — only apply to body.
        var firstNewline = raw.IndexOf("\n\n", StringComparison.Ordinal);
        if (firstNewline < 0) return raw; // single paragraph — leave alone
        var head = raw.Substring(0, firstNewline);
        var body = raw.Substring(firstNewline);

        // Guard: if body has no VI diacritics, leave alone. Technical/acronym text
        // (e.g. "THE SYSTEM USES LLM3 API TO PROCESS…") stays intact.
        if (!BodyHasVietnameseDiacritics(body)) return raw;

        var softenedBody = AllCapsBlockPattern.Replace(body, m =>
        {
            var words = m.Value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var sb = new System.Text.StringBuilder();
            foreach (var w in words)
            {
                if (w.Length == 0) continue;
                // Skip words with digits (acronyms like LLM3, API3)
                bool hasDigit = false;
                foreach (var ch in w) if (char.IsDigit(ch)) { hasDigit = true; break; }
                if (hasDigit) { sb.Append(w).Append(' '); continue; }
                // Title-case: first char upper, rest lower
                sb.Append(char.ToUpper(w[0])).Append(w.Substring(1).ToLower()).Append(' ');
            }
            var replaced = sb.ToString();
            // Preserve original trailing whitespace so next non-ALL-CAPS word stays
            // spaced correctly (e.g. "USER REQUESTS." with trailing space before "."
            // matching group — without this guard, "USER " gets title-cased to "User "
            // but the trailing space is lost when next group starts with non-letter
            // like '.', creating "UserREQUESTS.").
            bool origEndedWithWs = m.Length > 0 && (m.Value[m.Length - 1] == ' '
                                                  || m.Value[m.Length - 1] == '\t'
                                                  || m.Value[m.Length - 1] == '\n'
                                                  || m.Value[m.Length - 1] == '\r');
            return origEndedWithWs ? replaced : replaced.TrimEnd();
        });
        return head + softenedBody;
    }

    /// <summary>
    /// V-32.34: Collapse `---` separators that LLM emits mid-paragraph as section
    /// dividers (e.g. `thờ ngay. --- Bối cảnh: Khi giặc Minh tràn xuống...`).
    /// Markdown `---` only renders as `<hr>` at line start; mid-paragraph it's raw
    /// text leak. Replace `--- ` (preceded by whitespace OR start, followed by
    /// space + uppercase letter = section label) with `\n\n` paragraph break so the
    /// section label starts a fresh paragraph.
    /// <para>
    /// Pattern: <c>(?&lt;=[\\s\\.\\!\\?\\;\\,\\:]|^)---(?=\\s+[A-ZÀ-Ỹ])</c> matches `---`
    /// preceded by sentence-ending punctuation/whitespace and followed by uppercase.
    /// Preserves line-leading `---` (when used as intentional hr) since `(?<=^)` only
    /// matches at START of whole string, not at start of line. Conservative: only
    /// collapses when followed by uppercase label (clear section intent).
    /// </para>
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex MidParagraphDashSeparator =
        new(@"(?<=^|[\s\.!?\;,])---(?=\s+[A-ZÀ-Ỹ])",
            System.Text.RegularExpressions.RegexOptions.Compiled);

    private static string CollapseMidParagraphDashSeparator(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        return MidParagraphDashSeparator.Replace(raw, "\n\n");
    }

    /// <summary>
    /// V-32.35: Strip leading markdown header markers (`#`, `##`, `###`, etc.) at
    /// start of each line. FE doesn't render markdown so user sees raw `##` text.
    /// Drop the marker (and trailing whitespace) so the title remains as plain text,
    /// with the preceding/following `\n\n` paragraph break providing clear visual
    /// separation. Conservative:
    ///   - Multiline mode (`(?m)`) applies to each line independently.
    ///   - Matches `^#{1,6}\s*` only — won't touch mid-text `#` (e.g. "Phở #1").
    ///   - Doesn't touch `---` (separate pass V-32.34 handles dashes).
    /// </summary>
    private static readonly System.Text.RegularExpressions.Regex LineStartHashHeader =
        new(@"^#{1,6}\s*",
            System.Text.RegularExpressions.RegexOptions.Compiled
            | System.Text.RegularExpressions.RegexOptions.Multiline);

    private static string StripLineStartHashHeaders(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        return LineStartHashHeader.Replace(raw, string.Empty);
    }

    /// <summary>
    /// V-32.31: Cap response at MaxResponseWords. If exceeded, truncate at last sentence
    /// boundary (. ! ? or Vietnamese period) before the limit. Append marker so user
    /// knows content was trimmed.
    /// </summary>
    private static string CapLength(string raw, int maxWords)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        var words = raw.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length <= maxWords) return raw;

        // Walk back from word index maxWords-1 to find a sentence boundary (., !, ?, …, \n\n)
        // within last 20% of cap. If found, truncate there. Otherwise hard cut.
        int cutoff = maxWords;
        int searchFrom = Math.Max(0, maxWords - maxWords / 5);
        for (int i = maxWords - 1; i >= searchFrom; i--)
        {
            if (i < words.Length && IsSentenceBoundary(words[i]))
            {
                cutoff = i + 1;
                break;
            }
        }
        var truncated = string.Join(" ", words.Take(cutoff));
        return truncated + "… (đã rút gọn — hỏi tiếp nếu muốn biết thêm).";
    }

    private static bool IsSentenceBoundary(string word)
    {
        if (word.Length == 0) return false;
        char c = word[word.Length - 1];
        return c == '.' || c == '!' || c == '?' || c == '…';
    }

    /// <summary>
    /// Trả về (Corrected, Changed). Caller dùng <c>Changed</c> để quyết định emit
    /// <c>corrected_content</c> SSE event ở cuối stream.
    /// </summary>
    public Task<(string Corrected, bool Changed)> CorrectAsync(string raw, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(raw))
            return Task.FromResult((raw ?? string.Empty, false));

        // V-035b: chỉ còn cheap passes. Pass 3 (segmenter HTTP) đã bỏ: sau V-031 nó không sửa
        // thêm chữ dính nào (0/6 câu live) nhưng nối token bằng dấu cách ⇒ mất mọi xuống dòng
        // (vỡ bảng/bullet) và "[NOD]" → "[ NOD]" (avatar mất action, FE hiện thẻ thô).
        var cheap = RunCheapPasses(raw);
        return Task.FromResult((cheap, !string.Equals(cheap, raw, StringComparison.Ordinal)));
    }

    // ─────────────── Pass 0 helper ───────────────

    private static readonly System.Text.RegularExpressions.Regex ReasoningMarker =
        new(@"\b(the user|user is asking|user asks|let me|I should|I need to|I will|I'll|looking at|based on (the|my)|according to (the|my)|my rules|safety rails)\b",
            System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>
    /// V-32.8e: Strip English reasoning prologue. Một số LLM (đặc biệt MiniMax-M2.5-highspeed,
    /// M3.x) thỉnh thoảng sinh reasoning aloud bằng tiếng Anh trong response (vd
    /// "The user is asking about X. Let me think... I should politely decline...") trước khi vào
    /// câu trả lời thật sự bằng tiếng Việt. UX rất khó chịu. Heuristic: split content thành
    /// paragraphs (theo \n\n); tìm paragraph ĐẦU TIÊN có tỷ lệ chữ cái Việt (ă â ê ô ơ ư đ) ≥
    /// threshold; drop tất cả paragraphs phía trước.
    /// </summary>
    // V-32.33: Comprehensive VI diacritic set — NOT just `ăâêôơưđ` (which only covers
    // the 7 special consonants/ligatures, missing all 5 tone-mark sets for a/e/i/o/u/y).
    // Old set caused false positives like "Bạn có biết không" being classified as English
    // reasoning prologue because only ~7 of ~80 VI diacritic chars were counted. Result:
    // StripEnglishReasoningPrologue would DROP legitimate VI content as if it were English
    // preamble, causing chat bubble to start mid-sentence, lose context, and create
    // cascading `content_replace` events with startIndex=0 that wipe the FE bubble.
    // New set: ăâđêôơư (special) + complete tone-mark sets for a/e/i/o/u/y + their
    // uppercase counterparts. Total ~94 chars.
    private const string VietnameseDiacriticLetters =
        "ăâđêôơưĂÂĐÊÔƠƯ" +
        "àáảãạằắẳẵặầấẩẫậÀÁẢÃẠẰẮẲẴẶẦẤẨẪẬ" +
        "èéẻẽẹềếểễệÈÉẺẼẸỀẾỂỄỆ" +
        "ìíỉĩịÌÍỈĨỊ" +
        "òóỏõọồốổỗộờớởỡợÒÓỎÕỌỒỐỔỖỘỜỚỞỠỢ" +
        "ùúủũụừứửữựÙÚỦŨỤỪỨỬỮỰ" +
        "ỳýỷỹỵỲÝỶỸỴ";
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
        // V-040: chỉ xoá khi các đoạn đầu THẬT là suy luận nội bộ. Trước đây câu trả lời tiếng
        // Anh có đoạn sau chứa tên Việt ("Hàng Bạc…") bị mất toàn bộ đoạn đầu.
        for (int i = 0; i < firstViIdx; i++)
            if (!ReasoningMarker.IsMatch(paragraphs[i])) return raw;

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
