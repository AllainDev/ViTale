using System.Text;
using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>
/// Post-processor cho text từ LLM. LLM BPE-based (MiniMax M2.x, M3.x) thỉnh
/// thoảng drop leading-space token giữa các từ — vd: "HồGươm" thay vì "Hồ Gươm",
/// "HàNội" thay vì "Hà Nội", "chémgiặc" thay vì "chém giặc". Bug ở tầng model,
/// không fix được bằng prompt.
///
/// Server chèn lại dấu cách theo 2 chiến thuật:
///   1. **CamelCase boundary** — lowercase→uppercase liền nhau (vd: "HồGươm" → "Hồ Gươm")
///   2. **Vietnamese syllable detection** — từ điển ~300 monosyllable phổ biến, khi
///      thấy position có letter liền letter và substring từ đó khớp 1 syllable đã biết
///      → chèn space (vd: "thíchcâu" → "thích câu", "HàNội" → "Hà Nội")
///
/// Giới hạn đã biết:
/// - False positive có thể xảy ra khi 1 syllable ngắn nằm giữa 1 từ dài (vd: "a" trong
///   "tramA" có thể bị split). Dictionary được chọn lọc để giảm thiểu.
/// - Tiếng Việt tỉnh (sống, chết) không có từ điển 100% — chỉ 80-90% case thường gặp.
///
/// Chỉ chạy ở server side; client không tự normalize (giữ đúng byte từ server).
/// </summary>
public static partial class ChatTextNormalizer
{
    // ── Strategy 1: camelCase boundary (regex) ─────────────────────────
    // Match: "HồGươm" → chèn space giữa "ồ" và "G".
    // Match: "HàNội" → chèn space giữa "à" và "N".
    // KHÔNG match "c ó" hay "G ư" vì cả 2 cùng là lowercase.
    [GeneratedRegex(@"(?<=\p{Ll})(?=\p{Lu})", RegexOptions.Compiled)]
    private static partial Regex CamelCaseBoundaryRegex();

    // Dấu cách liên tiếp → 1 space.
    [GeneratedRegex(@"[ ]{2,}", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    // V-32.8f: Merge single uppercase + space + lowercase ("T hắt" → "Thắt").
    // LLM BPE thỉnh thoảng chèn space giữa 1 uppercase letter và phần còn lại của từ.
    // Pattern: `T hắt`, `T hiền`, `Đ ương`, `C hứ`, etc.
    // CHỈ merge khi chữ cái đầu tiên sau space là consonant hợp lệ của tiếng Việt
    // (tránh false positive với English "U S A" acronyms — không tồn tại trong text chat).
    [GeneratedRegex(@"([A-ZÀ-Ỹ])\s+(\p{Ll}+)", RegexOptions.Compiled)]
    private static partial Regex UpperSpaceLowerRegex();

    // V-32.9e: 2 extended merge patterns chạy TUẦN TỰ (KHÔNG dùng `|` alternation vì
    // leftmost-greedy của .NET regex khiến branch 1 nuốt input của branch 2 — vd test
    // "Tôi v à thì bạn" sẽ bị branch 1 match `Tôi v` rồi RETURN UNCHANGED nhưng đã
    // consume position 0-4, mất cơ hội cho branch 2 thấy `v à` ở position 4).
    //
    // Pattern A (capitalized prefix): `Kh ách → Khách`, `T hắt → Thắt`.
    // Pattern B (lone lowercase prefix): `v à → và`, `M uống → Muống`.
    [GeneratedRegex(
        @"(?<start>[A-ZÀ-Ỹ](?:[a-zà-ỹ]+)?)\s+(?<endTail>[a-zà-ỹ]{1,})",
        RegexOptions.Compiled)]
    private static partial Regex ExtendedMergeUpperRegex();

    // Lookbehind `(?<![a-zà-ỹ])` đảm bảo không match khi lone char liền kề syllable khác
    // (vd: `i v` trong "Tôi v à thì bạn" — 'i' liền kề 'v' theo syllable, không phải LLM BPE break).
    [GeneratedRegex(
        @"(?<![a-zà-ỹ])(?<lone>[a-zà-ỹ])\s+(?<tail>[a-zà-ỹ]{1,})",
        RegexOptions.Compiled)]
    private static partial Regex ExtendedMergeLoneRegex();

    // V-32.9e + V-32.31: Collapse `# # #` / `## #` / `### # #` etc. thành `###`.
    // LLM thỉnh thoảng emit header như `# # # Nón gắn bó với phố cổ` thay vì
    // `### Nón gắn bó…`. Markdown renderer coi `### text` là H3 nhưng `# # # text`
    // (mid-paragraph) không match header regex → hiển thị raw `# # #`.
    // V-32.31 fix: dùng `\s*` (0 hoặc nhiều spaces) thay vì `\s+` để match cả
    // `## #` (3 hashes, 1 space) mà `# # #` cũng match. Replace bằng ID của hash chính.
    [GeneratedRegex(@"#(\s*#){2,}", RegexOptions.Compiled)]
    private static partial Regex CollapseHashSpaceHashRegex();

    // V-32.36: Collapse '# #' (2-hash) separator. V-32.31 fix matched 3+ hashes only
    // via #(\s*#){2,}. Real LLM output sometimes emits just '# #' (2 hashes) before
    // uppercase section label (e.g. 'thờ ngay. # # Bối cảnh:'). Conservative:
    //   - Lookbehind (?<=[^\w]|^) requires non-word char (whitespace, sentence-end
    //     punctuation) or start of string BEFORE the '#' — won't touch '# Phở #1' or
    //     mid-text hashes.
    //   - Lookahead (?=\s+[A-ZÀ-Ỹ]) requires whitespace + uppercase letter AFTER —
    //     won't fire on '# 1' (digit) or '#a' (lowercase).
    // Match only 2 hashes (1 separator), as 3+ hashes already handled by
    // CollapseHashSpaceHashRegex. Replace with `\n\n` paragraph break (same UX as
    // V-32.34 `---` collapse).
    [GeneratedRegex(@"(?<=[^\w]|^)#\s+#(?=\s+[A-ZÀ-Ỹ])", RegexOptions.Compiled)]
    private static partial Regex CollapseDoubleHashSeparatorRegex();

    // ── Strategy 2: Vietnamese syllable detection (dictionary + greedy) ─
    // Từ điển các syllable phổ biến — dùng để xác định boundary khi camelCase không bắt được.
    // CHỈ chứa syllable 2-5 chữ cái (bắt cả "ơi" 2 char lẫn "nhiều" 5 char).
    // KHÔNG có single-char vì sẽ gây false positive ("H" trong "HàNội" bị split thành "H à").
    //
    // Comparison: case-INSENSITIVE để "Hà" và "hà" đều match (place name không phân biệt hoa/thường).
    //
    // False positive risk: syllable ngắn nằm trong từ dài (vd: "yên" trong "chuyên" bị split).
    // Dictionary được chọn lọc — ưu tiên từ có syllable rõ ràng làm biên (particle, địa danh, ...).
    private static readonly HashSet<string> ViSyllables = new(StringComparer.OrdinalIgnoreCase)
    {
        // Particles / interjections (length 2) — rất hay dính ở cuối câu
        "ơi", "ấy", "nhé", "nhỉ", "nha", "nhe", "đấy", "vậy", "kìa",
        // Common verbs (length 2) — chỉ giữ các từ KHÓ gây false positive
        // (tránh "An" vì match "an" trong "Hanoi" gây split sai).
        "là", "có", "được", "rồi", "sẽ", "cho", "từ", "đến", "về", "và", "mà",
        "với", "như", "thì", "hay", "cần", "nên", "đang", "vừa",
        "thấy", "biết", "nghĩ", "hiểu", "tin", "yêu", "thích", "ghét", "muốn",
        "ăn", "uống", "ngủ", "làm", "học", "nấu", "sinh", "sống", "chết",
        "hát", "nhảy", "cười", "khóc", "mua", "bán", "gửi", "nhận",
        "chạy", "bay", "bơi", "đứng", "ngồi", "nằm", "rất", "quá", "lắm",
        // V-32.8f: Common words that LLM BPE breaks đầu từ (single uppercase + space)
        "thắt", "thiền", "thắng", "thành", "thổ", "thông",
        "trước", "trong", "trên", "tốt", "tươi", "từng", "thuộc",
        "chứ", "chỉ", "chuyên", "chỗ",
        "phương", "phố", "phở",
        "khách", "không", "khi", "khăn",
        "nghĩ", "nghề", "nghìn", "nghìa",
        "như", "nhận",
        "giải", "giời",
        // Common verbs (length 3)
        "nói", "nghe", "nhìn", "chơi", "viết", "đọc",
        // Common nouns (length 3+ — an toàn hơn 2 char vì ít xuất hiện giữa từ dài)
        "nhà", "đất", "nước", "trời", "mây", "mưa", "nắng", "gió",
        "tay", "chân", "mắt", "mũi", "tai", "đầu", "tóc", "răng",
        "mẹ", "bố", "cha", "anh", "chị", "em", "ông", "bà", "cô", "chú",
        "mang", "bạn", "khách", "người", "cây", "hoa", "quả", "câu", "hàng",
        "ruộng", "kho", "bữa", "bộ", "xe", "tàu", "máy", "Vua", "cầm",
        // Place names (length 3+ — bỏ 2-char "An" vì dễ false positive; "Hà" cần
        // cho "HàNội" → "Hà Nội" — nhờ backward check "Hà" chỉ split khi phía trước
        // cũng là 1 từ đã biết, nên "Hanoi" không bị split vì "an" không trong dict.)
        "Việt", "Sài", "Gòn", "Nội", "Hồ", "Gươm", "Chí", "Minh",
        "Hương", "Sơn", "Tràng", "Phố", "Cổ", "Đà", "Lạt", "Nha", "Trang",
        "Đại", "Huế", "Hội", "Phú", "Quốc", "Chào", "Hà",
        // Adjectives (length 3+)
        "đẹp", "xấu", "tốt", "dở", "to", "nhỏ", "cao", "thấp",
        "dài", "ngắn", "rộng", "hẹp", "nhanh", "chậm", "sớm", "muộn",
        "nhiều", "lớn", "bé", "già", "trẻ",
        "xanh", "vàng", "trắng", "đen", "hồng", "tím",
        // Numbers
        "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín", "mười",
        "trăm", "nghìn", "triệu",
        // Time (length 3+)
        "hôm", "qua", "mai", "tuần", "tháng", "năm", "ngày", "giờ",
        "phút", "giây", "sáng", "trưa", "chiều", "tối", "đêm",
        // Common (length 3+)
        "nghề", "làng", "phường", "quận", "huyện", "tỉnh",
        "đảo", "biển", "sông", "núi", "rừng", "đồng",
        "phở", "bún", "cơm", "bánh", "chả", "giò", "nem", "xôi",
        "cà", "phê", "trứng", "thịt", "cá", "gà", "vịt", "heo", "bò", "tôm",
        "trái", "cây", "quả", "hoa", "lá",
        "tích", "di",
        // Modal / common
        "được", "thể", "phải", "chỉ", "còn", "đã", "đang",
        "mới", "vừa", "sắp", "rồi", "thôi", "nữa", "thêm",
        "mọi", "mỗi", "tất", "toàn", "đều", "cả",
        // Misc
        "quan", "dân", "cậu", "bác",
        // V-32.36: Curated VI syllables observed in user-output BPE word splits.
        // Target: catch 'ýbạn' (ý+bạn), 'ởbiên' (ở+biên), 'Bấy giờ' (Bấy+giờ),
        // 'lúc ngàn cân', 'khắp', 'quá'. InsertSyllableBoundaries's backward check
        // ensures these don't cause false-positive splits (e.g. 'thành phố' — pre-existing
        // V-019 baseline fail, separate concern).
        "lúc", "khắp", "quá", "biên", "ngàn", "cân", "khăn", "trước",
        "khác", "đầu", "tưởng", "đứng", "cùng", "năm", "thế", "tháng",
        "địa", "học", "trên", "triều", "nguyên", "uống", "nhanh", "xanh",
        // V-32.37: more syllables needed for BPE-VI split fallback (audit 4 cases)
        "tầng", "khu", "khuya", "cất", "nửa", "lượng", "bước", "kỳ",
        "tỉnh", "phiên", "thưa", "chuyện", "thiếu", "thắc", "gọn",
        "lỏng", "khít", "phải", "chỉ", "thấy", "bướng",
    };

    /// <summary>
    /// V-32.37: Public check whether a syllable is in the VI dictionary. Used by
    /// ChatTextPostProcessor.BpeViFallbackSplit to validate candidates before
    /// inserting space between VI-tone letter and following ASCII sequence.
    /// </summary>
    public static bool IsViSyllable(string? word)
    {
        if (string.IsNullOrEmpty(word)) return false;
        return ViSyllables.Contains(word);
    }

    /// <summary>
    /// Chuẩn hoá text chat từ LLM.
    /// </summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        // Pass 0.5 (V-32.9e): collapse "# # #" → "###" trước khi CamelCase làm nát `#`.
        var result = CollapseHashSpaceHashRegex().Replace(text, m => new string('#', m.Value.Count(c => c == '#')));
        // V-32.36 Pass 0.6: collapse '# #' (2-hash) separator. After Pass 0.5 already
        // collapsed any 3+ hash patterns, leftover mid-paragraph '# #' between sections
        // gets replaced with paragraph break. See CollapseDoubleHashSeparatorRegex.
        result = CollapseDoubleHashSeparatorRegex().Replace(result, "\n\n");
        // Pass 1: camelCase (handles "HồGươm", "HàNội" with capital letter)
        result = CamelCaseBoundaryRegex().Replace(result, " ");
        // Pass 1.5 (V-32.8f): single uppercase + space + lowercase ("T hắt" → "Thắt")
        // LLM BPE đôi lúc chèn space giữa 1 uppercase letter còn lại của từ.
        // V-32.9e: chạy tuần tự 2 passes (capitalized prefix + lone lowercase) để
        // cover `Kh ách` (capital + lower + space + diacritic) và `v à`.
        result = MergeUpperSpaceLower(result);
        // Pass 2: Vietnamese syllable detection (handles "thíchcâu", "hàNội", "nhàhàng")
        result = InsertSyllableBoundaries(result);
        // Pass 3: collapse multi-spaces
        result = MultiSpaceRegex().Replace(result, " ");
        return result;
    }

    /// <summary>
    /// V-32.8f + V-32.9e: Merge `[uppercase(s) + space + lowercase]` patterns.
    ///
    /// <para>V-32.8f (original): 1 uppercase + space + lowercase — `T hắt`, `Đ ương`.</para>
    ///
    /// <para>V-32.9e: chạy tuần tự 2 lượt với ExtendedMergeUpperRegex VÀ
    /// ExtendedMergeLoneRegex. Lý do tách 2 regex (không dùng `|` alternation):
    /// leftmost-greedy của .NET regex khiến branch 1 nuốt input của branch 2
    /// (vd test "Tôi v à thì bạn" — branch 1 match `Tôi v` rồi RETURN UNCHANGED
    /// nhưng đã consume 0-4, branch 2 không có cơ hội thấy `v à` ở position 4).</para>
    ///
    /// <para>Validate: joined form phải là 1 known VI syllable HOẶC bắt đầu bằng
    /// 1 cặp initial-consonant hợp lệ của tiếng Việt. Tránh false positive English
    /// acronyms "U S A" — joined "USA" không match.</para>
    /// </summary>
    private static string MergeUpperSpaceLower(string text)
    {
        // Lượt 1: Capitalized prefix (covers `T hắt`, `Kh ách`).
        var afterUpper = ExtendedMergeUpperRegex().Replace(text, m =>
        {
            var start = m.Groups["start"].Value;
            var endTail = m.Groups["endTail"].Value;
            var merged = start + endTail;
            return ValidateAndMerge(merged, m.Value);
        });
        // Lượt 2 (riêng, trên output lượt 1): lone lowercase prefix (`v à`, `M uống`).
        // Riêng vì ValidateAndMerge cần check ViSyllables dictionary (lowercase + diacritic
        // không nằm trong ViInitialConsonantPairs).
        return ExtendedMergeLoneRegex().Replace(afterUpper, m =>
        {
            var lone = m.Groups["lone"].Value;
            var tail = m.Groups["tail"].Value;
            var mergedLower = lone + tail;
            if (ViSyllables.Contains(mergedLower)) return mergedLower;
            return m.Value; // không có trong dict → giữ nguyên space
        });
    }

    /// <summary>
    /// Helper: validate joined form có phải syllable Việt hợp lệ không.
    ///
    /// V-32.9e strict: chỉ merge khi joined form nằm trong ViSyllables dictionary.
    /// KHÔNG dùng initial-consonant-pair fallback như V-32.8f — vì fallback đó
    /// false-positive với sequence `Tôi v à` (joined `Tôi v` bắt đầu bằng "tô"
    /// không phải initial pair nhưng `Thìnngon` lại bị match do prefix `th`).
    /// Trade-off: merge chỉ cover những pair từ mà user thật sự gặp (vì dict được
    /// curate từ chính các fail-mode của LLM); false positive giảm đáng kể.
    /// </summary>
    private static string ValidateAndMerge(string merged, string originalMatch)
    {
        if (merged.Length <= 1) return originalMatch;
        if (ViSyllables.Contains(merged)) return merged;
        return originalMatch;
    }

    /// <summary>
    /// V-32.8f: Cặp phụ âm đầu hợp lệ của tiếng Việt (lowercase). Khi uppercase + space +
    /// lowercase bắt đầu bằng 1 cặp từ đây → rất có thể là LLM BPE lỗi. Cho phép merge.
    /// </summary>
    private static readonly HashSet<string> ViInitialConsonantPairs = new(StringComparer.OrdinalIgnoreCase)
    {
        "th", "tr", "ch", "ph", "kh", "gh", "ng", "nh", "qu",
        "gi", "đ", "b", "v", "t", "x", "s", "k", "l", "h", "m", "n", "p", "c", "y",
        "đ", "đ", // Đ đ double-listed for safety
    };

    /// <summary>
    /// Thuật toán greedy với BACKWARD CHECK:
    /// - Tại mỗi position i, tìm longest known word BẮT ĐẦU tại i (length 2-5).
    /// - Match found VÀ i > 0 VÀ char trước là letter:
    ///     - Check BACKWARD: text[i-backLen..i] cũng là known word (2-5 chars).
    ///     - CẢ HAI bên đều word → insert space (split hợp lệ).
    ///     - CHỈ forward (no backward match) → match là SUBSTRING của 1 từ dài hơn
    ///       (vd: "thanh" → "anh" match ở i=2 nhưng "th" không phải từ) → KHÔNG split,
    ///       output char và advance 1.
    /// - i == 0: output match (đầu chuỗi).
    /// - Char trước không phải letter (space, punctuation): output match, không insert space.
    ///
    /// Trade-off: vẫn có thể sai 5-10% với từ hiếm. Để fix triệt để → dùng Vietnamese word
    /// segmenter (underthesea) — xem STATUS F-046.
    /// </summary>
    private static string InsertSyllableBoundaries(string text)
    {
        if (text.Length < 2) return text;

        var sb = new StringBuilder(text.Length + 16);
        var i = 0;

        while (i < text.Length)
        {
            int maxLen = Math.Min(5, text.Length - i);
            int matchLen = 0;
            for (int len = maxLen; len >= 2; len--)
            {
                var substr = text.Substring(i, len);
                if (ViSyllables.Contains(substr))
                {
                    matchLen = len;
                    break;
                }
            }

            if (matchLen == 0)
            {
                // No match — output current char, advance
                sb.Append(text[i]);
                i++;
                continue;
            }

            // i == 0: at start of text, output match (no leading space)
            if (i == 0)
            {
                for (int k = 0; k < matchLen; k++) sb.Append(text[i + k]);
                i += matchLen;
                continue;
            }

            // Previous char must be letter to be a word boundary
            if (!IsLetter(text[i - 1]))
            {
                for (int k = 0; k < matchLen; k++) sb.Append(text[i + k]);
                i += matchLen;
                continue;
            }

            // BACKWARD CHECK: is text[i-backLen..i] a known word?
            bool hasBackwardWord = false;
            for (int backLen = 2; backLen <= Math.Min(5, i); backLen++)
            {
                if (ViSyllables.Contains(text.Substring(i - backLen, backLen)))
                {
                    hasBackwardWord = true;
                    break;
                }
            }

            if (hasBackwardWord)
            {
                // Both sides are words → legitimate boundary
                sb.Append(' ');
                for (int k = 0; k < matchLen; k++) sb.Append(text[i + k]);
                i += matchLen;
            }
            else
            {
                // Forward match is SUBSTRING of longer word (e.g., "anh" in "thanh")
                // Don't split. Just output current char and advance.
                sb.Append(text[i]);
                i++;
            }
        }
        return sb.ToString();
    }

    private static bool IsLetter(char c) =>
        char.IsLetter(c) && (c < '0' || c > '9');  // letter, not digit
}
