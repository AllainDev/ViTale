using System.Text;
using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>
/// Gắn ảnh minh hoạ món (Wikimedia Commons, <c>frontend/public/dishes/</c>) cho câu trả lời về ăn uống.
/// Ảnh theo MÓN, không phải ảnh của quán — chú thích ghi tác giả + giấy phép, bấm ảnh mở trang gốc trên Commons (CC BY-SA).
///
/// <para>Chọn món: món khách hỏi trước, rồi món câu trả lời nhắc (theo thứ tự xuất hiện); bỏ nhãn khái quát
/// ("nem nướng" ⇒ không lấy "nem", "nướng"); chỉ món có ảnh; tối đa <see cref="MaxImages"/>.</para>
/// </summary>
public static partial class DishImages
{
    public const string Marker = "🍽";
    private const int MaxImages = 3;

    /// <param name="File">Đường dẫn tĩnh của FE, vd. "/dishes/pho.webp".</param>
    /// <param name="Page">Trang mô tả ảnh trên Commons (ghi công theo giấy phép).</param>
    public sealed record Image(string File, string Artist, string License, string Page);

    public static bool Has(string dish) => Images.ContainsKey(dish);

    public static IReadOnlyCollection<string> Keys => Images.Keys;

    public static string Append(string answer, string userMessage, string language)
    {
        if (!QueryIntent.IsFood(userMessage)) return answer;
        var body = MapLine().Replace(answer, ""); // tên quán trong dòng 📍 ("Bún Chả Hương Liên") không tính là món được nhắc
        var lower = body.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        var picked = DishCatalog.Asked(userMessage).Select(d => d.Key)
            .Concat(DishCatalog.Asked(body).OrderBy(d => d.Pattern.Match(lower).Index).Select(d => d.Key))
            .Distinct()
            .Where(Images.ContainsKey)
            .Take(MaxImages)
            .ToList();
        if (picked.Count == 0) return answer;

        var photo = language == "en" ? "Photo" : "Ảnh";
        var items = picked.Select(k =>
        {
            var img = Images[k];
            var caption = $"{Capitalize(k)} — {photo}: {img.Artist}, {img.License}, Wikimedia Commons".Replace("\"", "'");
            // Tên file Commons hay có ngoặc ("…_(1).jpg") ⇒ mã hoá, không thì ")" đóng link markdown giữa chừng.
            var page = img.Page.Replace("(", "%28").Replace(")", "%29");
            return $"[![{k}]({img.File} \"{caption}\")]({page})";
        });
        return $"{answer.TrimEnd()}\n\n{Marker} {string.Join(" ", items)}";
    }

    /// <summary>Bỏ dòng ảnh khỏi tin cũ trước khi đưa lại model làm lịch sử — model không cần (và hay chép lại) markdown ảnh.</summary>
    public static string StripLine(string content) => ImageLine().Replace(content, "").TrimEnd();

    private static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    [GeneratedRegex(@"📍[^\n]*")]
    private static partial Regex MapLine();

    [GeneratedRegex(@"\n*🍽[^\n]*")]
    private static partial Regex ImageLine();
}
