using System.Text;
using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>
/// Dữ liệu quán cào từ Michelin Guide ghi kèm "được Michelin xếp hạng Bib Gourmand từ 2023 đến 2026",
/// "Michelin gọi là quán đáng để xếp hàng"… ⇒ model nhắc lại nguyên văn như trích nguồn (chủ dự án thấy buồn cười).
/// Bỏ các vế câu nhắc Michelin trước khi đưa cho model, trừ khi khách hỏi đúng quán Michelin.
/// </summary>
public static class SourceMentions
{
    private static readonly Regex Mention = new(@"michelin|bib gourmand",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Câu kết thúc bằng . ! ? (giữ dấu) + khoảng trắng.</summary>
    private static readonly Regex Sentence = new(@"[^.!?]+(?:[.!?]+|$)\s*", RegexOptions.Compiled);

    public static bool AsksMichelin(string message) => Mention.IsMatch(message);

    /// <summary>
    /// Bỏ vế câu (ngăn bởi ", " / "; " / " — " ngoài ngoặc) có nhắc Michelin; vế đầu của câu có nhắc ⇒ bỏ cả câu.
    /// "Quán phở nổi tiếng, được Michelin xếp hạng từ 2023." ⇒ "Quán phở nổi tiếng."
    /// </summary>
    public static string Strip(string text)
    {
        if (!Mention.IsMatch(text)) return text;
        var sb = new StringBuilder();
        foreach (Match m in Sentence.Matches(text))
        {
            var s = m.Value;
            if (!Mention.IsMatch(s)) { sb.Append(s); continue; }
            var body = s.TrimEnd();
            var tail = s[body.Length..];
            var end = body.Length - body.TrimEnd('.', '!', '?').Length;
            var stop = body[^end..];
            var parts = SplitClauses(body[..^end]);
            if (parts.Count == 0 || Mention.IsMatch(parts[0].Text)) continue;
            sb.Append(parts[0].Text);
            foreach (var p in parts.Skip(1).Where(p => !Mention.IsMatch(p.Text))) sb.Append(p.Sep).Append(p.Text);
            sb.Append(stop).Append(tail);
        }
        return sb.ToString().Trim();
    }

    /// <summary>Nhãn món "phở bò; michelin" ⇒ "phở bò" (michelin không phải món).</summary>
    public static string StripDishLabel(string dishes) =>
        string.Join("; ", dishes.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(d => !Mention.IsMatch(d)));

    private static List<(string Sep, string Text)> SplitClauses(string s)
    {
        var parts = new List<(string, string)>();
        var depth = 0;
        var start = 0;
        var sep = "";
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (c is '(' or '“') depth++;
            else if (c is ')' or '”') depth = Math.Max(0, depth - 1);
            if (depth > 0) continue;
            var len = s.AsSpan(i).StartsWith(" — ") ? 3 : (c is ',' or ';') && i + 1 < s.Length && s[i + 1] == ' ' ? 2 : 0;
            if (len == 0) continue;
            parts.Add((sep, s[start..i]));
            sep = s.Substring(i, len);
            start = i + len;
            i += len - 1;
        }
        parts.Add((sep, s[start..]));
        return parts;
    }
}
