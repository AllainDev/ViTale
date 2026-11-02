using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>
/// Biến câu trả lời markdown của Mai thành văn bản để đọc to: bỏ thẻ action, URL, ký hiệu
/// markdown và dòng phân cách bảng (TTS sẽ đọc nguyên "sao sao", "gạch đứng"...).
/// </summary>
public static partial class SpeechText
{
    /// <summary>Trần ký tự gửi TTS — câu trả lời đã bị CapLength giới hạn, đây chỉ là chặn lạm dụng.</summary>
    public const int MaxChars = 2500;

    public static string ForSpeech(string markdown, string? language = null)
    {
        var en = language == "en";
        var s = ActionTag().Replace(markdown, " ");
        // Nguồn / tham khảo chỉ để đọc bằng mắt — đọc to "vi chấm wikipedia chấm org" nghe rất rối.
        s = SourceNote().Replace(s, " ");
        s = MapLine().Replace(s, " "); // dòng "📍 Bản đồ: …" (PlaceLinks) và "🍽 ảnh món" (DishImages) — chỉ để xem / bấm
        s = Citation().Replace(s, "");
        s = MdLink().Replace(s, "$1");
        s = Url().Replace(s, " ");
        s = BareDomain().Replace(s, " ");
        s = TableSeparator().Replace(s, " ");
        s = Pipe().Replace(s, ", ");
        s = LinePrefix().Replace(s, "");
        s = Emphasis().Replace(s, "");

        // Viết tắt TTS đọc sai (đo bằng Whisper 31/10): "550 m" ⇒ "em", "22:00" ⇒ "hai mươi hai không không",
        // "9h–21h" ⇒ dính thành một số.
        s = Approx().Replace(s, en ? "about " : "khoảng ");
        s = Km().Replace(s, en ? "$1 kilometers" : "$1 ki lô mét");
        s = Metres().Replace(s, en ? "$1 meters" : "$1 mét");
        if (!en)
        {
            s = ClockTime().Replace(s, m =>
            {
                var min = m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value;
                return $"{m.Groups[1].Value} giờ" + (min is "" or "00" ? "" : $" {min}");
            });
            s = HourRange().Replace(s, " đến ");
        }

        // Mỗi dòng (gạch đầu dòng, hàng bảng) là một ý ⇒ chấm câu để giọng đọc ngắt nghỉ.
        var lines = s.Split('\n')
            .Select(l => SpaceBeforePunct().Replace(Spaces().Replace(l, " "), "$1").Trim().Trim(',').Trim())
            .Where(l => l.Length > 0)
            .Select(l => char.IsPunctuation(l[^1]) ? l : l + ".");
        s = string.Join(' ', lines);

        if (s.Length <= MaxChars) return s;
        var cut = s.LastIndexOfAny(['.', '!', '?', '\n'], MaxChars - 1);
        return s[..(cut > MaxChars / 2 ? cut + 1 : MaxChars)].Trim();
    }

    [GeneratedRegex(@"\[(WAVE|SMILE|NOD|POINT|BOW|DANCE)\]")]
    private static partial Regex ActionTag();

    /// <summary>"Nguồn: …", "(Tham khảo: …)", "Source: …" tới hết dòng / dấu đóng ngoặc.</summary>
    [GeneratedRegex(@"\(?\b(?:nguồn(?:\s+tham\s+khảo)?|tham\s+khảo|sources?|references?)\s*:[^\n)]*\)?", RegexOptions.IgnoreCase)]
    private static partial Regex SourceNote();

    [GeneratedRegex(@"(?:📍|🍽)[^\n]*")]
    private static partial Regex MapLine();

    /// <summary>Chú thích kiểu [1], [12].</summary>
    [GeneratedRegex(@"\[\d{1,3}\]")]
    private static partial Regex Citation();

    /// <summary>Tên miền không có http(s)://, vd. vi.wikipedia.org/wiki/Áo_tứ_thân.</summary>
    [GeneratedRegex(@"\b(?:www\.)?[\w-]+(?:\.[\w-]+)*\.(?:com|org|net|vn|gov|edu|info|io)\b(?:/\S*)?", RegexOptions.IgnoreCase)]
    private static partial Regex BareDomain();

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)")]
    private static partial Regex MdLink();

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex Url();

    [GeneratedRegex(@"^\s*\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?\s*$", RegexOptions.Multiline)]
    private static partial Regex TableSeparator();

    [GeneratedRegex(@"[ \t]*\|[ \t]*")]
    private static partial Regex Pipe();

    [GeneratedRegex(@"^\s*(#{1,6}\s+|>\s*|[-*+]\s+|※\s*)", RegexOptions.Multiline)]
    private static partial Regex LinePrefix();

    [GeneratedRegex(@"\*{1,3}|_{2,}|`+|~~")]
    private static partial Regex Emphasis();

    /// <summary>"lễ phục ." còn lại sau khi bỏ "(Nguồn: …)".</summary>
    [GeneratedRegex(@"\s+([.,!?;:])")]
    private static partial Regex SpaceBeforePunct();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"~\s*(?=\d)")]
    private static partial Regex Approx();

    [GeneratedRegex(@"(\d+(?:[.,]\d+)?)\s?km\b")]
    private static partial Regex Km();

    /// <summary>"550 m", "5m" — không đụng "5 món", "5 mét" (chữ có dấu vẫn là \w ⇒ không có \b sau "m").</summary>
    [GeneratedRegex(@"(\d+(?:[.,]\d+)?)\s?m\b")]
    private static partial Regex Metres();

    /// <summary>"22:00", "15:30", "9h", "9h30".</summary>
    [GeneratedRegex(@"\b(\d{1,2})(?::(\d{2})|h(\d{2})?)\b")]
    private static partial Regex ClockTime();

    /// <summary>"9 giờ–21 giờ" ⇒ "9 giờ đến 21 giờ".</summary>
    [GeneratedRegex(@"(?<=giờ(?: \d{2})?)\s*[–-]\s*(?=\d)")]
    private static partial Regex HourRange();
}
