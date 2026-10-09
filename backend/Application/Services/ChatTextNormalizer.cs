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
        "là", "có", "được", "rồi", "sẽ", "cho", "từ", "đến", "về",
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
        "bạn", "khách", "người", "cây", "hoa", "quả", "câu", "hàng",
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
    };

    /// <summary>
    /// Chuẩn hoá text chat từ LLM.
    /// </summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        // Pass 1: camelCase (handles "HồGươm", "HàNội" with capital letter)
        var result = CamelCaseBoundaryRegex().Replace(text, " ");
        // Pass 1.5 (V-32.8f): single uppercase + space + lowercase ("T hắt" → "Thắt")
        // LLM BPE đôi lúc chèn space giữa 1 uppercase letter còn lại của từ.
        result = MergeUpperSpaceLower(result);
        // Pass 2: Vietnamese syllable detection (handles "thíchcâu", "hàNội", "nhàhàng")
        result = InsertSyllableBoundaries(result);
        // Pass 3: collapse multi-spaces
        result = MultiSpaceRegex().Replace(result, " ");
        return result;
    }

    /// <summary>
    /// V-32.8f: Merge `[A-Z] + space + lowercase` thành 1 từ liền. Risk: có thể merge
    /// cả acronyms "U S A" nhưng text chat tiếng Việt không có acronyms dạng này.
    /// Pass này xử lý pattern `T hắt`, `T hiền tuệ`, `Đ ương` (LLM BPE thường gặp).
    /// </summary>
    private static string MergeUpperSpaceLower(string text)
    {
        return UpperSpaceLowerRegex().Replace(text, m =>
        {
            var upper = m.Groups[1].Value;
            var lower = m.Groups[2].Value;
            var merged = upper + lower;
            // Đỡ false positive: chỉ merge khi merged là 1 known VI syllable,
            // hoặc nó BẮT ĐẦU BẰNG 1 cặp initial consonant hợp lệ của tiếng Việt.
            if (merged.Length <= 1) return m.Value;
            if (ViSyllables.Contains(merged)) return merged;
            // Check merged[:2] — nếu là cặp initial consonant Việt → merge
            if (merged.Length >= 2)
            {
                var prefix = merged.Substring(0, 2).ToLowerInvariant();
                if (ViInitialConsonantPairs.Contains(prefix)) return merged;
            }
            return m.Value;  // Keep original (space-preserved)
        });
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
