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

    public static string ForSpeech(string markdown)
    {
        var s = ActionTag().Replace(markdown, " ");
        s = MdLink().Replace(s, "$1");
        s = Url().Replace(s, " ");
        s = TableSeparator().Replace(s, " ");
        s = Pipe().Replace(s, ", ");
        s = LinePrefix().Replace(s, "");
        s = Emphasis().Replace(s, "");

        // Mỗi dòng (gạch đầu dòng, hàng bảng) là một ý ⇒ chấm câu để giọng đọc ngắt nghỉ.
        var lines = s.Split('\n')
            .Select(l => Spaces().Replace(l, " ").Trim().Trim(',').Trim())
            .Where(l => l.Length > 0)
            .Select(l => char.IsPunctuation(l[^1]) ? l : l + ".");
        s = string.Join(' ', lines);

        if (s.Length <= MaxChars) return s;
        var cut = s.LastIndexOfAny(['.', '!', '?', '\n'], MaxChars - 1);
        return s[..(cut > MaxChars / 2 ? cut + 1 : MaxChars)].Trim();
    }

    [GeneratedRegex(@"\[(WAVE|SMILE|NOD|POINT|BOW|DANCE)\]")]
    private static partial Regex ActionTag();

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

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
