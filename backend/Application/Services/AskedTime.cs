using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>
/// Giờ khách nhắc trong câu hỏi ("11 giờ đêm", "23h30", "2 giờ sáng", "tối nay lúc 9h", "nửa đêm", "11pm") —
/// để tính quán mở / đóng vào giờ đó thay vì giờ hiện tại. Không nhắc giờ cụ thể ⇒ null (dùng giờ hiện tại).
/// </summary>
public static partial class AskedTime
{
    /// <summary>
    /// Thời điểm (giờ Hà Nội) khách hỏi tới, tính từ <paramref name="now"/>: hôm nay nếu giờ đó chưa qua quá 1 tiếng,
    /// không thì ngày mai ("2 giờ sáng" hỏi lúc 11h trưa ⇒ 2h sáng mai).
    /// </summary>
    public static DateTime? Find(string message, DateTime now)
    {
        var t = PlaceLinks.Fold(message);
        int? hour = null, minute = 0;

        if (Midnight().IsMatch(t)) hour = 0;
        else if (En().Match(t) is { Success: true } en)
        {
            var h = int.Parse(en.Groups["h"].Value);
            if (h is < 1 or > 12) return null;
            hour = en.Groups["ap"].Value == "pm" ? h % 12 + 12 : h % 12;
            minute = en.Groups["m"].Success ? int.Parse(en.Groups["m"].Value) : 0;
        }
        else if (Vi().Match(t) is { Success: true } vi)
        {
            var h = int.Parse(vi.Groups["h"].Value);
            minute = vi.Groups["m"].Success ? int.Parse(vi.Groups["m"].Value) : 0;
            var period = vi.Groups["after"].Success ? vi.Groups["after"].Value
                : vi.Groups["before"].Success ? vi.Groups["before"].Value : "";
            hour = ToHour(h, period);
        }
        if (hour is not { } hh || hh > 23 || minute is not { } mm || mm > 59) return null;

        var at = now.Date.AddHours(hh).AddMinutes(mm);
        return at < now.AddHours(-1) ? at.AddDays(1) : at;
    }

    /// <summary>"9 tối" ⇒ 21; "2 đêm" ⇒ 2; "11 đêm" ⇒ 23; "1 trưa" ⇒ 13; không có buổi ⇒ hiểu theo 24 giờ.</summary>
    private static int? ToHour(int h, string period)
    {
        if (h > 23) return null;
        return period switch
        {
            "sang" => h == 12 ? 0 : h,
            "trua" => h <= 5 ? h + 12 : h,
            "chieu" or "toi" => h == 12 ? 0 : h < 12 ? h + 12 : h,
            "dem" or "khuya" => h == 12 ? 0 : h is >= 6 and < 12 ? h + 12 : h,
            _ => h,
        };
    }

    [GeneratedRegex(@"\b(?:nua dem|midnight)\b")]
    private static partial Regex Midnight();

    [GeneratedRegex(@"(?<!\d)(?<h>\d{1,2})(?:[:.](?<m>\d{2}))?\s*(?<ap>am|pm)\b")]
    private static partial Regex En();

    // "11 gio dem", "23h30", "23:30", "toi nay luc 9h", "9 gio 15 toi" (đã bỏ dấu). Số nhà ("74 hang quat") không có h/gio ⇒ không khớp.
    [GeneratedRegex(@"(?:\b(?<before>sang|trua|chieu|toi|dem|khuya)\b(?:\s+(?:nay|mai))?(?:\s+(?:luc|tam|khoang))?\s+)?(?<!\d)(?<h>\d{1,2})(?:\s*(?:h|gio)(?![a-z])(?:\s*(?<m>\d{2})(?:\s*phut)?)?|:(?<m>\d{2}))(?:\s+(?<after>sang|trua|chieu|toi|dem|khuya)\b)?")]
    private static partial Regex Vi();
}
