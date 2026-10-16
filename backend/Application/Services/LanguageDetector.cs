using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>
/// Đoán câu khách viết bằng tiếng Việt hay tiếng Anh — quyết định persona, bài KB, nhãn link và giọng đọc.
/// Đếm phiếu theo từ:
/// - Tiếng Việt: từ có dấu (viết thường = 1 phiếu; viết hoa đầu = 0,3 vì hay là tên riêng: "Tell me about Hồ Gươm")
///   và từ tiếng Việt thường gặp khi gõ KHÔNG dấu ("ke chuyen ho guom di", "an gi ngon gan day").
/// - Tiếng Anh: từ chức năng / hay hỏi ("where", "the", "eat"…).
/// Hoà hoặc không có phiếu ("ok", "pho") ⇒ null: dùng ngôn ngữ trang.
/// Bỏ các từ trùng hai thứ tiếng khi bỏ dấu ("an", "can", "the", "day", "do", "on", "sang", "bay"…).
/// </summary>
public static partial class LanguageDetector
{
    private static readonly HashSet<string> En = new(StringComparer.Ordinal)
    {
        "the", "is", "are", "was", "were", "what", "where", "when", "how", "why", "who", "which",
        "i", "me", "my", "you", "your", "we", "it", "this", "that", "there", "to", "of", "in", "at",
        "for", "from", "with", "about", "and", "or", "near", "nearby", "best", "good", "tell", "story",
        "please", "eat", "food", "drink", "try", "visit", "go", "should", "could", "would", "does",
        "recommend", "place", "places", "restaurant", "restaurants", "want", "like", "any", "some", "much",
        "open", "today", "tonight", "thanks", "thank", "hello", "hi", "around", "here", "lake", "street",
    };

    /// <summary>Từ tiếng Việt (đã bỏ dấu) hay gặp khi gõ không dấu, không trùng từ tiếng Anh phổ biến.</summary>
    private static readonly HashSet<string> Vi = new(StringComparer.Ordinal)
    {
        "la", "gi", "cua", "cho", "toi", "minh", "ve", "voi", "khong", "duoc", "co", "mot", "nhung", "nay",
        "ke", "chuyen", "dau", "nao", "sao", "nhe", "nha", "di", "den", "gan", "quan", "ngon", "muon", "hay",
        "va", "thi", "ma", "nhu", "rat", "lam", "qua", "roi", "chua", "kia", "oi", "bao", "nhieu", "gio",
        "hom", "mai", "trua", "chieu", "dem", "nuoc", "pho", "bun", "banh", "cha", "ca", "che", "xoi", "lau",
        "chay", "uong", "choi", "tham", "quanh", "duong", "ho", "ngoi", "nghe", "biet", "giup", "goi", "dep",
        "re", "mo", "ngay", "nguoi", "cam", "ban", "em", "anh", "chi",
    };

    /// <summary>"vi", "en" hoặc null nếu không chắc.</summary>
    public static string? Detect(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return null;
        double vi = 0, en = 0;
        foreach (Match m in Word().Matches(message))
        {
            var word = m.Value;
            var folded = Fold(word);
            if (folded != word.ToLowerInvariant()) // có dấu / đ
                vi += char.IsUpper(word[0]) ? 0.3 : 1;
            else if (En.Contains(folded)) en++;
            else if (Vi.Contains(folded)) vi += 0.8;
        }
        if (Math.Abs(vi - en) < 1) return null; // một từ không dấu mơ hồ ("pho") chưa đủ
        return vi > en ? "vi" : "en";
    }

    private static string Fold(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(ch));
        return sb.ToString();
    }

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();
}
