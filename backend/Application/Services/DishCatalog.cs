using System.Text.RegularExpressions;
using Application.DTOs;

namespace Application.Services;

/// <summary>
/// Từ vựng món: nhãn lưu ở cột <c>dishes</c> (hanoi_knowledge, food_places) + mẫu nhận ra món trong câu khách hỏi.
/// Mẫu chạy trên chữ thường CÒN dấu: "phở" ≠ "phố" (bỏ dấu thì trùng). Mỗi nhãn phải khớp chính mẫu của nó (có test).
///
/// <para>Cùng một chữ có thể là nhiều món: "nem" = nem rán, nem cua bể, nem nướng, nem chua, nem cuốn. Nhãn cụ thể ghi
/// <see cref="Dish.Broader"/> là các nhãn khái quát hơn ⇒ khách hỏi "nem nướng" thì bỏ "nem" và "nướng" khỏi món cần tìm,
/// không gợi quán bún chả có nem rán. Quán gắn đủ cả nhãn khái quát (quán nem nướng gắn "nem nướng; nem; nướng") nên hỏi
/// chung "nem" vẫn ra.</para>
///
/// <para>Script nhập OSM (mm-out/tools/osm_import.py) có bản sao các mẫu này để gắn món từ tên quán — sửa ở đây thì sửa cả ở đó.</para>
/// </summary>
public static class DishCatalog
{
    public sealed record Dish(string Key, Regex Pattern, params string[] Broader);

    private static Dish D(string key, string pattern, params string[] broader) =>
        new(key, new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant), broader);

    public static readonly IReadOnlyList<Dish> All = new[]
    {
        D("phở", @"phở|\bpho\b(?!\s+(hue|co|street))"),
        D("phở gà", @"phở gà|\bpho ga\b|chicken pho", "phở"),
        D("phở bò", @"phở bò|\bpho bo\b|beef pho", "phở"),
        D("phở cuốn", @"phở cuốn|\bpho cuon\b", "phở"),
        D("phở xào", @"phở xào|\bpho xao\b", "phở"),
        D("bún", @"\bbún\b|\bbun\b|vermicelli"),
        D("bún chả", @"bún chả|\bbun cha\b", "bún"),
        D("bún riêu", @"bún riêu|\bbun rieu\b|crab noodle", "bún"),
        D("bún bò", @"bún bò|\bbun bo\b", "bún"),
        D("bún thang", @"bún thang|\bbun thang\b", "bún"),
        D("bún đậu", @"bún đậu|\bbun dau\b", "bún"),
        D("bún cá", @"bún cá|\bbun ca\b|fish noodle", "bún"),
        D("bún ốc", @"bún ốc|\bbun oc\b|snail noodle", "bún", "ốc"),
        D("bún ngan", @"bún ngan|\bbun ngan\b", "bún", "ngan"),
        D("bún mọc", @"bún mọc|\bbun moc\b", "bún"),
        D("miến", @"miến(?!g)|\bmien\b|glass noodle"), // (?!g): "chả miếng" không phải miến
        D("mì", @"(?<!bánh\s)\bm[ìỳ]\b|\bramen\b|udon|wonton|\bmi (van than|xao|quang)\b"),
        D("bánh mì", @"bánh m[ìỳ]|\bbanh mi\b|sandwich|baguette"),
        D("bánh cuốn", @"bánh cuốn|\bbanh cuon\b|rice roll"),
        D("bánh tôm", @"bánh tôm|\bbanh tom\b|shrimp cake"),
        D("bánh đa cua", @"bánh đa|\bbanh da\b"),
        D("bánh xèo", @"bánh xèo|\bbanh xeo\b|sizzling pancake"),
        D("quà chiều", @"bánh gối|bánh giò|bánh đúc|\bbanh (goi|gio|duc)\b|quà chiều|afternoon snack"),
        D("nem", @"\bnem\b|spring rolls?"),
        D("nem rán", @"nem rán|chả giò|\bnem ran\b|\bcha gio\b|fried spring rolls?", "nem"),
        D("nem cua bể", @"nem cua bể|\bnem cua be\b|crab spring rolls?", "nem rán", "nem"),
        D("nem nướng", @"nem nướng|nem lụi|\bnem (nuong|lui)\b|grilled pork (sausage|skewer)", "nem", "nướng"),
        D("nem chua", @"nem chua|fermented pork", "nem"),
        D("nem cuốn", @"nem cuốn|gỏi cuốn|\b(nem|goi) cuon\b|fresh spring rolls?|summer rolls?", "nem"),
        D("chả cá", @"chả cá|\bcha ca\b|turmeric fish"),
        D("lươn", @"lươn(?!g)|\beel\b"), // (?!g): phố "Lương Văn Can" không phải lươn
        D("xôi", @"xôi|\bxoi\b|sticky rice"),
        D("lẩu", @"lẩu|\blau\b|hot ?pot"),
        D("cháo", @"cháo|\bchao\b|congee|porridge"),
        D("ốc", @"\bốc\b|\bsnails?\b|\boc\b"), // \b: "quốc" không phải ốc
        D("nướng", @"\bnướng\b|\bnuong\b|bbq|barbecue|\bgrill"),
        D("cơm", @"\bcơm\b|\bcom\b|broken rice|rice dish"),
        D("vịt", @"\bvịt\b|\bvit\b|\bduck\b"),
        D("ngan", @"\bngan\b|muscovy"),
        D("hải sản", @"hải sản|\bhai san\b|sea ?food"),
        D("chay", @"\bchay\b|vegetarian|vegan"),
        D("cà phê", @"cà phê|\bcafe\b|café|coffee|\bca phe\b"),
        D("cà phê trứng", @"cà phê trứng|\bca phe trung\b|egg coffee", "cà phê"),
        D("trà", @"\btrà\b|(?<!(kiểm|thanh|tìm)\s)\btra\b(?!\s+(cứu|soát|hỏi|lại))|\btea\b"), // "kiểm tra", "tra cứu" không phải trà
        D("trà sữa", @"trà sữa|\btra sua\b|bubble tea|milk tea", "trà"),
        D("nước ép", @"nước ép|sinh tố|\bnuoc ep\b|\bsinh to\b|juice|smoothie"),
        D("kem", @"\bkem\b|ice cream|gelato"),
        D("chè", @"\bchè\b|\bche\b|sweet soup"),
        D("bánh ngọt", @"bánh ngọt|\bbanh ngot\b|bakery|patisserie|\bcakes?\b|pastr|dessert"),
        D("bia", @"\bbia\b|\bbeer\b"),
        D("bar", @"\bbar\b|cocktail|\bpubs?\b"),
        D("pizza", @"pizz"),
        D("burger", @"burger"),
        D("gà rán", @"gà rán|\bga ran\b|fried chicken"),
        D("đồ nhật", @"đồ nhật|món nhật|nhật bản|\b(do|mon) nhat\b|japanese|sushi|sashimi|teppanyaki"),
        D("đồ hàn", @"đồ hàn|món hàn|hàn quốc|\b(do|mon) han\b|korean|kimbap|tokbokki|tteok"),
        D("món thái", @"món thái|\bmon thai\b|\bthai (food|cuisine)\b"),
        D("món ấn", @"món ấn|ấn độ|indian|curry"),
        D("món âu", @"món âu|món tây|món ý|món pháp|nhà hàng (ý|pháp)\b|\bmon (au|tay)\b|western|european|french|italian|pasta|steak|bít tết|\bbit tet\b"),
        D("món hoa", @"món hoa|món trung|\bmon (hoa|trung)\b|chinese|dim ?sum|há cảo|sủi cảo"),
        D("món việt", @"món việt|\bmon viet\b|vietnamese (food|cuisine|dish)"),
        D("michelin", @"michelin"),
    };

    /// <summary>Món khách hỏi trong câu; bỏ nhãn khái quát khi đã có nhãn cụ thể hơn ("nem nướng" ⇒ không tìm "nem", "nướng").</summary>
    public static IReadOnlyList<Dish> Asked(string message)
    {
        var lower = Normalize(message);
        var hit = All.Where(d => d.Pattern.IsMatch(lower)).ToList();
        return hit.Where(d => !hit.Any(o => o.Broader.Contains(d.Key))).ToList();
    }

    /// <summary>Quán bán một trong các món: có cột dishes thì xét đúng cột đó, chưa có thì xét chữ trong tên / bài.</summary>
    public static bool Serves(HanoiKnowledgeChunk place, IReadOnlyList<Dish> wanted)
    {
        var text = Normalize(place.Dishes ?? $"{place.Topic}\n{place.Question}\n{place.Answer}");
        return wanted.Any(d => d.Pattern.IsMatch(text));
    }

    /// <summary>Nhãn để model đọc: bỏ nhãn khái quát đã có nhãn cụ thể hơn và "món việt" khi đã có món khác
    /// ("nem; nem nướng; nướng; món việt" ⇒ "nem nướng").</summary>
    public static string Specific(string dishes)
    {
        var keys = dishes.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
        var broader = All.Where(d => keys.Contains(d.Key)).SelectMany(d => d.Broader).ToHashSet();
        var kept = keys.Where(k => !broader.Contains(k)).ToList();
        if (kept.Count > 1) kept.Remove("món việt");
        return string.Join("; ", kept);
    }

    /// <summary>Dựng sẵn dấu (NFC) rồi chữ thường: bàn phím iOS / macOS và một số tên quán OSM dùng dấu tách rời (NFD) ⇒ "phở" không khớp.</summary>
    private static string Normalize(string s) => s.Normalize(System.Text.NormalizationForm.FormC).ToLowerInvariant();
}
