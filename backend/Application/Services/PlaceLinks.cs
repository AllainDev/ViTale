using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Application.DTOs;

namespace Application.Services;

/// <summary>
/// Gắn link Google Maps cho quán ăn mà câu trả lời nhắc tới. Link do server dựng từ bài KB,
/// không để model tự viết (model chép URL có dấu tiếng Việt hay sai, hoặc bịa quán).
///
/// <para>Quy ước: bài KB category "food" là một địa điểm khi topic có dạng "Tên quán – số nhà phố".
/// Chỉ gắn link khi câu trả lời nhắc tên quán HOẶC địa chỉ (so không dấu, không hoa thường, nguyên cụm từ) —
/// model hay viết tên khác đi ("Phở Gia Truyền" thay vì "Phở Bát Đàn") nhưng vẫn chép đúng địa chỉ.</para>
/// </summary>
public static class PlaceLinks
{
    public const string Marker = "📍";
    private const int MaxLinks = 3;

    public static string Append(string answer, IEnumerable<HanoiKnowledgeChunk> chunks, string language)
    {
        var folded = Fold(answer);
        var links = chunks
            .Where(c => c.Category == "food")
            .Select(c => c.Topic.Split(" – ", 2, StringSplitOptions.TrimEntries))
            .Where(p => p.Length == 2 && p[0].Length > 0 && (Mentions(folded, p[0]) || Mentions(folded, p[1])))
            .Select(p => $"[{p[0]}](https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString($"{p[0]}, {p[1]}, Hà Nội")})")
            .Distinct()
            .Take(MaxLinks)
            .ToList();
        if (links.Count == 0) return answer;

        var label = language == "en" ? "Map" : "Bản đồ";
        return $"{answer.TrimEnd()}\n\n{Marker} {label}: {string.Join(" · ", links)}";
    }

    /// <summary>Có cụm `phrase` đứng riêng (không dính chữ/số hai bên: "1 Chân Cầm" không khớp "21 Chân Cầm").</summary>
    private static bool Mentions(string folded, string phrase) =>
        Regex.IsMatch(folded, $@"(?<![\p{{L}}\d]){Regex.Escape(Fold(phrase))}(?![\p{{L}}\d])");

    /// <summary>Bỏ dấu + chữ thường: "Phở Thìn" ≈ "pho thin".</summary>
    private static string Fold(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(ch));
        return sb.ToString();
    }
}
