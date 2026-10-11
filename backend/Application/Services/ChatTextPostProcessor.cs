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
        // V-32.31: Pass 2.7 — soften aggressive ALL CAPS body. LLM sometimes emits entire
        // paragraphs in BOLD ALL CAPS for "drama" effect (e.g. story mode) which is hard
        // to read. Convert sequences of ≥5 ALL-CAPS words in body to Title Case. Skip the
        // first paragraph (likely intentional title) and skip words with digits (acronyms).
        var pass2_7 = SoftenAllCapsBody(pass2_6);
        // V-32.34: Pass 2.71 — collapse mid-paragraph `---` separators. LLM in story mode
        // emits `--- Bối cảnh:` or `--- Turning point:` between paragraphs to act as a
        // section divider, but markdown `---` only renders as `<hr>` at line start, not
        // mid-paragraph. User sees raw `---` text leaking. Collapse to `\n\n` paragraph
        // break (matches story flow). Trigger: `---` preceded by whitespace/start AND
        // followed by space + uppercase letter (clearly a label, not the LLM's
        // intentional hr like `---` alone on a line — handler preserves line-leading
        // `---` cases via `(?<=^|\s)` lookbehind limited to whitespace anchors).
        var pass2_71 = CollapseMidParagraphDashSeparator(pass2_7);
        // V-32.35: Pass 2.72 — strip leading `#` markdown header markers at line start.
        // V-32.31 already collapses '# # #' / '## #' / '### # #' → '###' via Normalize.
        // But '## ' or '### ' (cleanly emitted by LLM in story mode) survives and renders
        // as raw markdown in FE (FE doesn't parse markdown, shows literal `##` text).
        // Drop pure header markers (1-6 # followed by space, or `##` BPE-merged to word)
        // so user sees clean title text + paragraph break instead of `## Bối cảnh:`.
        var pass2_72 = StripLineStartHashHeaders(pass2_71);
        // V-32.37: Pass 2.73 — BPE-VI fallback split. InsertSyllableBoundaries (V-32.0
        // + V-32.36 dict extension) misses BPE-lowercase-VI splits like 'ýthêm',
        // 'ởkhu', 'ýbạn', 'ởbiên' because backward check requires BOTH sides of
        // boundary to be known VI syllables. LLM BPE artifacts typically emit
        // [VI-tone-letter][ASCII-word-start], where the VI letter was stray from
        // a previous word and the ASCII word is a known syllable. New heuristic:
        // scan text for VI-tone-letter positions; if next 2-4 chars form a known
        // ViSyllables dict entry, insert space BEFORE that match. Conservative:
        // only fire when forward candidate is in dict (avoids false splits on
        // legitimate VI words whose boundary letters happen to overlap).
        var pass2_73 = BpeViFallbackSplit(pass2_72);
        // V-32.31: Pass 2.8 — cap response length at MaxWords (default 350) on word boundary
        // to enforce persona rule 2 (length discipline). Truncated responses end with
        // "... (continues nếu cần)" marker so user knows more was available.
        var pass2_8 = CapLength(pass2_73, MaxResponseWords);
        return pass2_8;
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
    /// V-32.37: VI-tone-letter set used by BpeViFallbackSplit. These are lowercase
    /// Vietnamese letters with diacritic tone marks (ă, â, ê, ô, ơ, ư with tones,
    /// plus ơ/ư/đ standalones). When one of these is followed immediately by 2-4
    /// chars forming a known VI syllable (in ViSyllables dictionary), it's almost
    /// always a BPE merge artifact (legitimate VI text would have a space there).
    /// </summary>
    private static bool IsViToneLetter(char ch)
    {
        // Covers all Vietnamese tones: àáảãạ (a), ằắẳẵặ (ă), ầấẩẫậ (â),
        // èéẻẽẹ (e), ềếểễệ (ê), ìíỉĩị (i), òóỏõọ (o), ồốổỗộ (ô),
        // ờớởỡợ (ơ), ùúủũụ (u), ừứửữự (ư), ỳýỷỹỵ (y).
        return ch switch
        {
            'à' or 'á' or 'ả' or 'ã' or 'ạ' or
            'ằ' or 'ắ' or 'ẳ' or 'ẵ' or 'ặ' or
            'ầ' or 'ấ' or 'ẩ' or 'ẫ' or 'ậ' or
            'è' or 'é' or 'ẻ' or 'ẽ' or 'ẹ' or
            'ề' or 'ế' or 'ể' or 'ễ' or 'ệ' or
            'ì' or 'í' or 'ỉ' or 'ĩ' or 'ị' or
            'ò' or 'ó' or 'ỏ' or 'õ' or 'ọ' or
            'ồ' or 'ố' or 'ổ' or 'ỗ' or 'ộ' or
            'ờ' or 'ớ' or 'ở' or 'ỡ' or 'ợ' or
            'ù' or 'ú' or 'ủ' or 'ũ' or 'ụ' or
            'ừ' or 'ứ' or 'ử' or 'ữ' or 'ự' or
            'ỳ' or 'ý' or 'ỷ' or 'ỹ' or 'ỵ' => true,
            _ => false
        };
    }

    /// <summary>
    /// V-32.37: BPE-VI fallback split. Iterate text positions; at each VI-tone-letter
    /// position, check if the next 2-4 chars form a known ViSyllables entry. If yes,
    /// insert space before that match. Conservative:
    ///   - Forward candidate MUST be in ViSyllables dict (avoids false splits on
    ///     random char sequences).
    ///   - Match length 2-4 (BPE artifacts typically merge 2 short syllables; longer
    ///     matches are already handled by InsertSyllableBoundaries).
    ///   - Skip if previous char is also a VI-tone letter (rare; would handle mid-word).
    /// </summary>
    private static string BpeViFallbackSplit(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw ?? string.Empty;
        var sb = new System.Text.StringBuilder(raw.Length + 16);
        int i = 0;
        while (i < raw.Length)
        {
            var ch = raw[i];
            bool splitHere = false;
            if (IsViToneLetter(ch) && i + 1 < raw.Length)
            {
                // Only consider split if previous char is whitespace OR punctuation
                // (not in middle of a VI word). This prevents e.g. splitting 'hết' into
                // 'h ết' if 'ế' happens to match.
                bool prevIsBoundary = i == 0 || !char.IsLetter(raw[i - 1]);
                if (prevIsBoundary)
                {
                    int maxLen = Math.Min(4, raw.Length - i - 1);
                    for (int len = maxLen; len >= 2; len--)
                    {
                        var candidate = raw.Substring(i + 1, len);
                        if (ChatTextNormalizer.IsViSyllable(candidate))
                        {
                            sb.Append(ch).Append(' ').Append(candidate);
                            i += 1 + len;
                            splitHere = true;
                            break;
                        }
                    }
                }
            }
            if (!splitHere)
            {
                sb.Append(ch);
                i++;
            }
        }
        return sb.ToString();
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
