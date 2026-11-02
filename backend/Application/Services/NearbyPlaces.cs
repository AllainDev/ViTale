using System.Text.RegularExpressions;
using Application.DTOs;

namespace Application.Services;

/// <summary>
/// Chọn quán gần vị trí khách, linh hoạt theo nguồn vị trí:
/// 1. Khách nhắc chỗ trong câu ("gần Hồ Gươm", "ở phố Hàng Bạc", "near West Lake", "gần Phở Thìn") —
///    ưu tiên vì khách có thể hỏi trước cho nơi sắp tới;
/// 2. GPS trình duyệt gửi kèm (chỉ nhận khi nằm trong Hà Nội);
/// 3. Không có ⇒ ChatPromptBuilder nhắc model hỏi khách đang ở đâu.
/// Có nhắc món ("bún chả", "coffee") thì chỉ lấy quán bán món đó (xa mấy cũng báo khoảng cách);
/// không nhắc món thì lấy quán gần nhất.
/// </summary>
public static partial class NearbyPlaces
{
    public sealed record Origin(string Label, double Lat, double Lon);
    /// <summary>Hours: trạng thái mở cửa lúc hỏi (null = KB không có giờ).</summary>
    public sealed record Nearby(HanoiKnowledgeChunk Place, double Meters, OpeningHours.Status? Hours = null);
    /// <summary>DishNotFound: khách nhắc món nhưng không quán nào trong KB bán ⇒ Items là quán gần nhất bất kỳ.</summary>
    public sealed record Result(IReadOnlyList<Nearby> Items, bool DishNotFound);

    public const int MaxResults = 3;
    /// <summary>Không nhắc món: chỉ lấy quán trong bán kính này (đi bộ / xe ôm ngắn), không có thì lấy gần nhất.</summary>
    private const double NearRadiusM = 2000;
    /// <summary>Quán có bài KB (đã soát nguồn, có giờ) xếp như gần hơn chừng này so với quán danh bạ OSM —
    /// cách nhau dưới ~4 phút đi bộ thì giới thiệu quán KB trước.</summary>
    private const double KbPlaceBonusM = 300;

    /// <summary>Hỏi món mà không nói đang ở đâu ("nem nướng ở đâu ngon") ⇒ tìm quanh trung tâm phố cổ.</summary>
    public static Origin CityCentre(string language) =>
        new(language == "en" ? "Hoan Kiem Lake (city centre)" : "Hồ Gươm (trung tâm)", 21.0287, 105.8521);

    /// <summary>Địa danh (tên đã bỏ dấu, nhiều cách gọi) — toạ độ lấy từ Google Maps 10/2026.</summary>
    private static readonly (string[] Names, string Label, double Lat, double Lon)[] Landmarks =
    {
        (new[] { "ho guom", "ho hoan kiem", "bo ho", "hoan kiem lake", "sword lake", "hoan kiem" }, "Hồ Gươm", 21.0287, 105.8521),
        (new[] { "thap rua", "turtle tower" }, "Tháp Rùa", 21.0278, 105.8523),
        (new[] { "dong xuan", "dong xuan market" }, "chợ Đồng Xuân", 21.0381, 105.8500),
        (new[] { "ta hien", "ta hien street", "beer street" }, "phố Tạ Hiện", 21.0349, 105.8521),
        (new[] { "pho co", "old quarter", "36 pho phuong" }, "phố cổ", 21.0339, 105.8521),
        (new[] { "ho tay", "west lake", "tay ho" }, "Hồ Tây", 21.0532, 105.8261),
        (new[] { "truc bach", "ho truc bach", "truc bach lake" }, "Hồ Trúc Bạch", 21.0455, 105.8386),
        (new[] { "van mieu", "quoc tu giam", "temple of literature" }, "Văn Miếu – Quốc Tử Giám", 21.0281, 105.8357),
        (new[] { "lang bac", "lang chu tich", "ba dinh", "quang truong ba dinh", "ho chi minh mausoleum", "mausoleum" }, "Lăng Bác", 21.0369, 105.8347),
        (new[] { "hoang thanh", "hoang thanh thang long", "imperial citadel", "thang long citadel" }, "Hoàng thành Thăng Long", 21.0352, 105.8403),
        (new[] { "nha hat lon", "opera house", "hanoi opera house" }, "Nhà hát Lớn", 21.0243, 105.8576),
        (new[] { "nha tho lon", "nha tho", "st joseph", "st. joseph's cathedral", "cathedral" }, "Nhà thờ Lớn", 21.0286, 105.8489),
        (new[] { "cau long bien", "long bien bridge" }, "cầu Long Biên", 21.0431, 105.8578),
        (new[] { "hoa lo", "nha tu hoa lo", "hoa lo prison" }, "nhà tù Hỏa Lò", 21.0253, 105.8465),
        (new[] { "chua tran quoc", "tran quoc pagoda" }, "chùa Trấn Quốc", 21.0479, 105.8369),
        (new[] { "den quan thanh", "quan thanh temple" }, "đền Quán Thánh", 21.0430, 105.8365),
        (new[] { "chua mot cot", "one pillar pagoda" }, "Chùa Một Cột", 21.0359, 105.8336),
        (new[] { "cot co", "cot co ha noi", "hanoi flag tower", "flag tower" }, "Cột cờ Hà Nội", 21.0326, 105.8398),
        (new[] { "o quan chuong", "quan chuong" }, "Ô Quan Chưởng", 21.0374, 105.8525),
        (new[] { "phu tay ho" }, "Phủ Tây Hồ", 21.0551, 105.8197),
        (new[] { "bao tang dan toc hoc", "museum of ethnology", "ethnology museum" }, "Bảo tàng Dân tộc học", 21.0403, 105.7987),
        (new[] { "duong tau", "pho duong tau", "train street", "phung hung" }, "phố đường tàu Phùng Hưng", 21.0304, 105.8445),
        (new[] { "ga ha noi", "hanoi station", "hanoi railway station" }, "ga Hà Nội", 21.0251, 105.8412),
        (new[] { "times city" }, "Times City", 20.9945, 105.8677),
        (new[] { "royal city" }, "Royal City", 21.0028, 105.8151),
        (new[] { "keangnam", "landmark 72" }, "Keangnam Landmark 72", 21.0168, 105.7838),
        (new[] { "lotte", "lotte center" }, "Lotte Center", 21.0321, 105.8126),
        (new[] { "cong vien thong nhat", "thong nhat park" }, "công viên Thống Nhất", 21.0143, 105.8440),
        (new[] { "ho thien quang" }, "hồ Thiền Quang", 21.0184, 105.8455),
        (new[] { "my dinh", "san my dinh", "my dinh stadium" }, "sân vận động Mỹ Đình", 21.0205, 105.7639),
        (new[] { "trang tien plaza", "trang tien" }, "Tràng Tiền Plaza", 21.0248, 105.8533),
        (new[] { "bach khoa", "dai hoc bach khoa" }, "Đại học Bách khoa", 21.0062, 105.8431),
        (new[] { "xuan dieu" }, "phố Xuân Diệu (Tây Hồ)", 21.0644, 105.8282),
        (new[] { "bat trang", "lang gom bat trang", "bat trang pottery village" }, "làng gốm Bát Tràng", 20.9746, 105.9134),
        (new[] { "vincom ba trieu" }, "Vincom Bà Triệu", 21.0115, 105.8497),
        (new[] { "cho long bien", "long bien market" }, "chợ Long Biên", 21.0413, 105.8505),
        (new[] { "dong kinh nghia thuc", "quang truong dong kinh nghia thuc" }, "quảng trường Đông Kinh Nghĩa Thục", 21.0320, 105.8515),
    };

    /// <summary>Từ chỉ chỗ đứng trước tên địa điểm ("gần", "ở", "near"…) — tránh hiểu "chả cá" (món) thành phố Chả Cá.
    /// Cho phép số nhà / ngõ chen giữa ("gần 35 Nguyễn Chí Thanh", "ở số 13A phố Lò Đúc", "near 24/2 Le Van Huu").</summary>
    private const string Cue = @"(?:gan|o|tai|quanh|khu|canh|doi dien|near|around|at|in|by|next to|close to)\s+"
        + @"(?:(?:so|ngo|ngach|no\.?)\s+)?(?:(?<no>\d+)[a-z]?(?:[/-]\d+[a-z]?)*\s+)?(?:pho\s+|duong\s+|khu\s+|cho\s+|the\s+)?";

    public static bool InHanoi(double lat, double lon) => lat is > 20.5 and < 21.4 && lon is > 105.3 and < 106.1;

    /// <summary>Chỗ khách nhắc trong câu: địa danh, tên phố có quán, hoặc tên quán. null nếu không nhắc.</summary>
    public static Origin? FindMentionedPlace(string message, IReadOnlyList<HanoiKnowledgeChunk> places)
    {
        var folded = PlaceLinks.Fold(message);
        var groups = Landmarks
            .SelectMany(l => l.Names.Select(n => (Name: n, l.Label, l.Lat, l.Lon, Street: false, No: (int?)null)))
            .Concat(PlaceAnchors(places))
            .GroupBy(c => c.Name) // địa danh đứng trước trong nhóm ⇒ thắng phố trùng tên
            .OrderByDescending(g => g.Key.Length); // "ho tay" trước "tay"
        foreach (var g in groups)
        {
            if (!folded.Contains(g.Key)) continue;
            var m = Regex.Match(folded, $@"(?<![\p{{L}}\d]){Cue}{Regex.Escape(g.Key)}(?![\p{{L}}\d])");
            if (!m.Success) continue;
            var first = g.First();
            if (!first.Street) return new Origin(first.Label, first.Lat, first.Lon);
            // Phố dài vài km: có số nhà ⇒ lấy quán có số gần nhất; không ⇒ giữa các quán trên phố.
            if (m.Groups["no"].Success && int.TryParse(m.Groups["no"].Value, out var no)
                && g.Where(c => c.No.HasValue).MinBy(c => Math.Abs(c.No!.Value - no)) is { No: not null } near)
                return new Origin(first.Label, near.Lat, near.Lon);
            return new Origin(first.Label, g.Average(c => c.Lat), g.Average(c => c.Lon));
        }
        return null;
    }

    /// <summary>Tên quán và tên phố (bỏ số nhà / ngõ) của các quán có toạ độ. Tên quán danh bạ OSM không làm mốc:
    /// tên chung chung ("Phở", "Cafe") hay chuỗi nhiều chi nhánh ("Highlands Coffee") sẽ bắt nhầm.</summary>
    private static IEnumerable<(string Name, string Label, double Lat, double Lon, bool Street, int? No)> PlaceAnchors(
        IReadOnlyList<HanoiKnowledgeChunk> places)
    {
        foreach (var p in places)
        {
            var parts = p.Topic.Split(" – ", 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || p.Latitude is not { } lat || p.Longitude is not { } lon) continue;
            if (!p.IsDirectory) yield return (PlaceLinks.Fold(parts[0]), parts[0], lat, lon, false, null);
            var street = AlleyPrefix().Replace(HouseNumber().Replace(parts[1], ""), "");
            var no = StreetNumber().Match(parts[1]);
            if (street.Length >= 4)
                yield return (PlaceLinks.Fold(street), street, lat, lon, true, no.Success ? int.Parse(no.Groups[1].Value) : null);
        }
    }

    /// <summary>
    /// <paramref name="localNow"/>: giờ Hà Nội lúc hỏi, hoặc giờ khách hỏi tới khi <paramref name="askedTime"/>
    /// ("11 giờ đêm ăn gì"). Quán đóng vào giờ đó xếp sau quán mở / không rõ giờ (không loại hẳn: khách có thể
    /// hỏi trước cho tối nay) — prompt ghi trạng thái để model nói rõ.
    /// </summary>
    public static Result Pick(string message, Origin origin, IReadOnlyList<HanoiKnowledgeChunk> places, DateTime localNow,
        string language = "vi", bool askedTime = false)
    {
        var wanted = DishCatalog.Asked(message);
        var all = places
            .Where(p => p.Latitude.HasValue && p.Longitude.HasValue)
            .Select(p => new Nearby(p, Meters(origin.Lat, origin.Lon, p.Latitude!.Value, p.Longitude!.Value),
                OpeningHours.At(p.OpeningHours, localNow, language, askedTime)))
            .OrderBy(n => n.Hours is { Open: false }) // OrderBy ổn định ⇒ trong mỗi nhóm vẫn gần trước xa sau
            .ThenBy(n => n.Place.IsDirectory ? n.Meters : n.Meters - KbPlaceBonusM)
            .ToList();
        if (wanted.Count > 0)
        {
            var serving = all.Where(n => DishCatalog.Serves(n.Place, wanted)).ToList();
            if (serving.Count > 0) return new Result(serving.Take(MaxResults).ToList(), false);
        }
        var near = all.Where(n => n.Meters <= NearRadiusM).ToList();
        return new Result((near.Count > 0 ? near : all).Take(MaxResults).ToList(), wanted.Count > 0);
    }

    /// <summary>Khoảng cách đường chim bay (haversine), mét.</summary>
    public static double Meters(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6_371_000;
        static double Rad(double d) => d * Math.PI / 180;
        var a = Math.Pow(Math.Sin(Rad(lat2 - lat1) / 2), 2)
                + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(Rad(lon2 - lon1) / 2), 2);
        return 2 * R * Math.Asin(Math.Sqrt(a));
    }

    /// <summary>"~350 m (5 phút đi bộ)" / "~2,4 km".</summary>
    public static string Describe(double meters, string language)
    {
        var walk = (int)Math.Ceiling(meters / 80); // ~4,8 km/h
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var dist = meters < 1000
            ? string.Create(inv, $"~{Math.Max(50, Math.Round(meters / 50) * 50):0} m")
            : string.Create(inv, $"~{meters / 1000:0.0} km").Replace('.', language == "en" ? '.' : ',');
        if (meters > 1500) return dist;
        return language == "en" ? $"{dist} ({walk} min walk)" : $"{dist} ({walk} phút đi bộ)";
    }

    [GeneratedRegex(@"^\d+[A-Za-z]?(?:-\d+)?\s+")]
    private static partial Regex HouseNumber();

    [GeneratedRegex(@"^(?:ngõ|ngách)\s+(?:\d+[A-Za-z]?\s+)?")]
    private static partial Regex AlleyPrefix();

    /// <summary>Vị trí trên phố chính: "13A Lò Đúc" ⇒ 13; "19 ngõ 67 Tô Ngọc Vân" ⇒ 67 (đầu ngõ).</summary>
    [GeneratedRegex(@"^(?:\d+\S*\s+)?(?:(?:ngõ|ngách)\s+)?(\d+)")]
    private static partial Regex StreetNumber();
}
