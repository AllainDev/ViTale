using System;
using System.Text;

namespace Application.Services;

/// <summary>
/// V-32 — Tách các âm tiết tiếng Việt đã bị dính (do LLM BPE-based drop leading-space).
///
/// Bổ sung cho <see cref="ChatTextNormalizer"/>: chỗ Normalize dùng camelCase + 300-syllable
/// dictionary + backward check (an toàn nhưng không cover được cụm lowercase dài
/// như "trongmộtconhồ"). WordSplitter dùng forward greedy longest-match với dictionary
/// ~1500 entries (~1500 entries curated, chỉ FULL WORDS không phải fragment).
///
/// Thuật toán:
///   tại mỗi position i, tìm longest known word BẮT ĐẦU tại i (length 2..8).
///   - Không có match → output char (giữ nguyên từng ký tự)
///   - Có match length L → nếu i &gt; 0 và char trước là letter → chèn space, output L chars, advance L
///   - i == 0 hoặc char trước không phải letter → output L chars (no leading space)
/// 
/// Trade-off vs BACKWARD CHECK (cách của ChatTextNormalizer):
///   - Forward greedy phủ được "trongmộtconhồ" vì match "trong" rồi "một" rồi "con" rồi "hồ"
///   - Backward check fail trên các chuỗi có fragment-lẻ ("thanh" → không split vì "th" không trong dict).
///     Forward greedy KHÔNG split "thanh" vì "thanh" là 1 entry dict — forward greedy match
///     length 5 trước khi thử nhỏ hơn.
///   - An toàn đảm bảo: dict curated KHÔNG chứa 2-char fragment (vd "th", "an", "ch")
///     và compound words được add đầy đủ ("thanh", "trong", ...) để greed match full.
///
/// Performance: O(text × maxLen × 1) = O(text) cho maxLen=8 (HashSet lookup O(1)).
/// Trên response 2K chars: &lt;10ms.
///
/// Chained by <see cref="ChatTextPostProcessor"/>.
/// </summary>
public static class VietnameseWordSplitter
{
    public const int MinWordLength = 2;
    public const int MaxWordLength = 8;

    /// <summary>
    /// Tách các âm tiết dính nhau trong text (lowercase hoặc sau khi Normalize).
    /// Returns null-safe, idempotent trên text đã có spaces (chỉ insert space between
    /// letter-letter khi 2 word cạnh nhau match dict).
    /// </summary>
    public static string Split(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text ?? string.Empty;

        // Idempotent shortcut: nếu text đã có spaces giữa các char thường liền nhau,
        // algorithm dưới vẫn re-scan but sẽ no-op (giữa 2 word đã match chỉ re-match).
        // Không cần check upfront.

        var sb = new StringBuilder(text.Length + 32);
        int i = 0;
        while (i < text.Length)
        {
            int matchLen = FindLongestMatch(text, i);

            if (matchLen == 0)
            {
                // No match → output current char, advance 1
                sb.Append(text[i]);
                i++;
                continue;
            }

            // Match found — emit space before if i > 0 and previous char is letter
            if (i > 0 && IsLetter(text[i - 1]))
            {
                sb.Append(' ');
            }

            for (int k = 0; k < matchLen; k++)
            {
                sb.Append(text[i + k]);
            }

            i += matchLen;
        }

        return sb.ToString();
    }

    /// <summary>
    /// Tìm longest known word BẮT ĐẦU tại position <paramref name="i"/>.
    /// Returns 0 if no match (kể cả 2-char min).
    /// Quét từ longest xuống để ưu tiên khớp dài (compound over fragment).
    /// </summary>
    private static int FindLongestMatch(string text, int i)
    {
        int maxLen = Math.Min(MaxWordLength, text.Length - i);
        // Substring allocates nhưng mỗi response chỉ chạy 1 lần với text <10K chars,
        // cost: O(text × maxLen) = ~20K substring cho text 2500 chars × 8 maxLen.
        // Chấp nhận được để code đơn giản. Nếu cần tối ưu: dùng HashSet.GetAlternateLookup(span).
        for (int len = maxLen; len >= MinWordLength; len--)
        {
            if (VietnameseWordDictionary.Words.Contains(text.Substring(i, len)))
            {
                return len;
            }
        }
        return 0;
    }

    /// <summary>
    /// Letter (Bao gồm ASCII letter + Unicode Vietnamese diacritics).
    /// Loại trừ digit — "M3" không nên bị tách dù "M" + "3".
    /// </summary>
    private static bool IsLetter(char c) =>
        char.IsLetter(c) && !char.IsDigit(c);
}
