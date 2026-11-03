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
/// model hay viết tên khác đi ("Phở Gia Truyền" thay vì "Phở Bát Đàn") nên khớp thêm cột aliases và địa chỉ.</para>
/// </summary>
public static partial class PlaceLinks
{
    public const string Marker = "📍";
    private const int MaxLinks = 3;

    /// <param name="origin">Biết khách đang ở đâu (GPS / chỗ khách nhắc) ⇒ link chỉ đường từ đó tới quán.</param>
    public static string Append(string answer, IEnumerable<HanoiKnowledgeChunk> chunks, string language,
        NearbyPlaces.Origin? origin = null)
    {
        answer = StripLine(answer); // dòng 📍 chỉ do server gắn; model hay chép lại từ lịch sử
        var inv = CultureInfo.InvariantCulture;
        string Url(string query) => origin is null
            ? $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(query)}"
            : string.Create(inv, $"https://www.google.com/maps/dir/?api=1&origin={origin.Lat},{origin.Lon}&destination={Uri.EscapeDataString(query)}");
        var folded = Fold(answer);
        var candidates = chunks
            .Where(c => c.Category == "food")
            .Select(c => (Parts: c.Topic.Split(" – ", 2, StringSplitOptions.TrimEntries), Aliases: SplitAliases(c.Aliases), c.IsDirectory))
            .Where(x => x.Parts.Length == 2 && x.Parts[0].Length > 0)
            .Select(x => (x.Parts, x.IsDirectory,
                Names: x.Aliases.Prepend(x.Parts[0]).Where(name => Mentions(folded, name)).ToList(),
                ByAddress: MentionsAddress(folded, x.Parts[1])))
            .Where(x => x.Names.Count > 0 || x.ByAddress)
            .ToList();
        // "Bún chả Hương Liên – 24 Lê Văn Hưu" khớp cả trong "Cửa Hàng Bún Chả Hương Liên – 38 Hàng Buồm" ⇒ tên chỉ khớp
        // vì nằm trong tên dài hơn của quán khác thì bỏ, trừ khi câu trả lời nhắc đúng địa chỉ của nó.
        var linked = candidates
            .Where(x => x.ByAddress || x.Names.Any(name => !candidates.Any(o => o.Parts != x.Parts
                && Fold(o.Parts[0]).Length > Fold(name).Length && Fold(o.Parts[0]).Contains(Fold(name)) && o.Names.Count > 0)))
            .Select(x => (Link: $"[{x.Parts[0]}]({Url($"{x.Parts[0]}, {x.Parts[1]}, Hà Nội")})", x.IsDirectory))
            .DistinctBy(x => x.Link)
            .Take(MaxLinks)
            .ToList();
        if (linked.Count == 0) return answer;
        var links = linked.Select(x => x.Link).ToList();
        // ODbL: quán lấy từ danh bạ OSM ⇒ ghi công nguồn ngay cạnh.
        if (linked.Any(x => x.IsDirectory)) links.Add(HanoiKnowledgeChunk.OsmSource);

        var label = (language == "en", origin is null) switch
        {
            (true, true) => "Map", (true, false) => "Directions",
            (false, true) => "Bản đồ", (false, false) => "Chỉ đường",
        };
        return $"{answer.TrimEnd()}\n\n{Marker} {label}: {string.Join(" · ", links)}";
    }

    /// <summary>Bỏ dòng 📍 (link bản đồ) — khỏi câu trả lời model trước khi server gắn, và khỏi tin cũ trước khi đưa lại làm lịch sử.</summary>
    public static string StripLine(string content) => MapLine().Replace(content, "").TrimEnd();

    [GeneratedRegex(@"\n*📍[^\n]*")]
    private static partial Regex MapLine();

    private static IEnumerable<string> SplitAliases(string? aliases) =>
        (aliases ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Có cụm `phrase` đứng riêng (không dính chữ/số hai bên: "1 Chân Cầm" không khớp "21 Chân Cầm").</summary>
    internal static bool Mentions(string folded, string phrase) =>
        Regex.IsMatch(folded, $@"(?<![\p{{L}}\d]){Regex.Escape(Fold(phrase))}(?![\p{{L}}\d])");

    /// <summary>Như <see cref="Mentions"/> nhưng địa chỉ đứng sau "ngõ/ngách" là địa chỉ khác:
    /// "67 Tô Ngọc Vân" không khớp trong "19 ngõ 67 Tô Ngọc Vân".</summary>
    private static bool MentionsAddress(string folded, string address) =>
        Regex.IsMatch(folded, $@"(?<![\p{{L}}\d])(?<!(?:ngo|ngach|hem)\s){Regex.Escape(Fold(address))}(?![\p{{L}}\d])");

    /// <summary>Bỏ dấu + chữ thường: "Phở Thìn" ≈ "pho thin".</summary>
    internal static string Fold(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(ch));
        return sb.ToString();
    }
}
