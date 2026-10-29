using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>
/// Đọc giờ mở cửa dạng con của OSM opening_hours (lấy từ Google Maps, lưu ở cột opening_hours):
/// "Mo-Su 06:00-10:30,17:00-21:30; Mo off". Luật sau đè luật trước; "22:00-02:00" = qua nửa đêm;
/// "00:00-24:00" = cả ngày. Chuỗi sai định dạng ⇒ coi như không biết giờ (null), không đoán.
/// </summary>
public static partial class OpeningHours
{
    public sealed record Status(bool Open, string Text);

    private static readonly string[] DayCodes = { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" };

    /// <summary>Giờ Việt Nam (UTC+7, không đổi giờ mùa hè).</summary>
    public static DateTime VietnamNow() => DateTime.UtcNow.AddHours(7);

    /// <summary>
    /// Đang mở hay đóng lúc <paramref name="local"/> (giờ Hà Nội) + câu mô tả ngắn; null nếu không biết giờ.
    /// <paramref name="asked"/>: <paramref name="local"/> là giờ khách hỏi tới (không phải bây giờ) ⇒ nói "vào giờ đó".
    /// </summary>
    public static Status? At(string? spec, DateTime local, string language, bool asked = false)
    {
        var week = Parse(spec);
        if (week is null) return null;
        var en = language == "en";
        var day = ((int)local.DayOfWeek + 6) % 7; // Mo = 0
        var t = local.Hour * 60 + local.Minute;
        string OpenText(int e) => asked
            ? (en ? $"open at that time, closes {Clock(e)}" : $"mở vào giờ đó, đóng lúc {Clock(e)}")
            : (en ? $"open now, closes {Clock(e)}" : $"đang mở, đóng lúc {Clock(e)}");

        foreach (var (s, e) in week[day])
            if (s <= t && t < e)
                return new(true, e - s >= 1440 && s == 0 ? (en ? "open 24 hours" : "mở cả ngày") : OpenText(e));
        foreach (var (_, e) in week[(day + 6) % 7]) // ca qua nửa đêm của hôm qua
            if (e > 1440 && t < e - 1440)
                return new(true, OpenText(e));

        var next = week[day].Where(i => i.Start > t).Select(i => i.Start).DefaultIfEmpty(-1).Min();
        if (next >= 0)
            return new(false, asked
                ? (en ? $"closed at that time, opens {Clock(next)}" : $"giờ đó đang đóng, mở lúc {Clock(next)}")
                : (en ? $"closed now, opens {Clock(next)}" : $"đang đóng, mở lại lúc {Clock(next)}"));
        return new(false, week[day].Count == 0
            ? (asked ? (en ? "closed that day" : "hôm đó nghỉ") : (en ? "closed today" : "hôm nay nghỉ"))
            : (asked ? (en ? "closed by then" : "giờ đó đã đóng cửa") : (en ? "closed for today" : "hôm nay đã đóng cửa")));
    }

    private static string Clock(int minutes) => $"{minutes / 60 % 24:00}:{minutes % 60:00}";

    /// <summary>7 ngày (Mo..Su), mỗi ngày các ca (phút từ 0h; ca qua nửa đêm có End &gt; 1440).</summary>
    private static List<(int Start, int End)>[]? Parse(string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec)) return null;
        var week = Enumerable.Range(0, 7).Select(_ => new List<(int, int)>()).ToArray();
        foreach (var rule in spec.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var m = Rule().Match(rule);
            if (!m.Success) return null;
            var days = new List<int>();
            foreach (var part in m.Groups["days"].Value.Split(','))
            {
                var ends = part.Split('-');
                var a = Array.IndexOf(DayCodes, ends[0]);
                var b = ends.Length == 2 ? Array.IndexOf(DayCodes, ends[1]) : a;
                if (a < 0 || b < 0) return null;
                for (var d = a; ; d = (d + 1) % 7) { days.Add(d); if (d == b) break; } // "Sa-Mo" vòng qua tuần
            }
            var times = new List<(int, int)>();
            if (m.Groups["times"].Value != "off")
                foreach (var range in m.Groups["times"].Value.Split(','))
                {
                    var r = Range().Match(range);
                    if (!r.Success) return null;
                    int Min(string g) => int.Parse(r.Groups[g + "h"].Value) * 60 + int.Parse(r.Groups[g + "m"].Value);
                    var (s, e) = (Min("s"), Min("e"));
                    if (s >= 1440 || e > 1440) return null;
                    times.Add((s, e <= s ? e + 1440 : e));
                }
            foreach (var d in days) week[d] = new List<(int, int)>(times);
        }
        return week;
    }

    [GeneratedRegex(@"^(?<days>(?:Mo|Tu|We|Th|Fr|Sa|Su)(?:-(?:Mo|Tu|We|Th|Fr|Sa|Su))?(?:,(?:Mo|Tu|We|Th|Fr|Sa|Su)(?:-(?:Mo|Tu|We|Th|Fr|Sa|Su))?)*)\s+(?<times>off|[\d:,\-]+)$")]
    private static partial Regex Rule();

    [GeneratedRegex(@"^(?<sh>\d{2}):(?<sm>\d{2})-(?<eh>\d{2}):(?<em>\d{2})$")]
    private static partial Regex Range();
}
