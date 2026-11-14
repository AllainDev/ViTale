using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>Đoán ý định câu hỏi bằng từ khoá — đủ cho chọn KB / nhiệt độ / quán gần, không cần gọi model.</summary>
public static partial class QueryIntent
{
    /// <summary>Muốn nghe chuyện / lịch sử ⇒ ưu tiên bài history/culture, giảm temperature cho bớt bịa.</summary>
    public static bool IsStory(string? message) => !string.IsNullOrEmpty(message) && Story().IsMatch(message);

    /// <summary>Hỏi ăn uống. Câu có dấu ⇒ so trên chữ gốc (bỏ dấu thì "phố cổ" thành "pho co", "tham quan" lẫn "quán",
    /// "xin chào" lẫn "cháo"); câu gõ không dấu mới so trên chữ đã bỏ dấu.</summary>
    public static bool IsFood(string? message)
    {
        if (string.IsNullOrEmpty(message)) return false;
        var lower = message.ToLowerInvariant();
        var folded = PlaceLinks.Fold(lower);
        return folded != lower ? FoodAccented().IsMatch(lower) : Food().IsMatch(folded);
    }

    /// <summary>"Gần đây", "near me"… — cần vị trí của khách.</summary>
    public static bool IsNearMe(string? message) => !string.IsNullOrEmpty(message) && NearMe().IsMatch(PlaceLinks.Fold(message));

    /// <summary>Hỏi sự kiện / chương trình / chỗ đi chơi ⇒ ưu tiên bài category event + liệt kê sự kiện đang / sắp diễn ra.
    /// So trên chữ đã bỏ dấu: các cụm dưới đây không lẫn với câu thường khi mất dấu.</summary>
    public static bool IsEvent(string? message) => !string.IsNullOrEmpty(message) && Event().IsMatch(PlaceLinks.Fold(message));

    [GeneratedRegex(@"\b(su kien|le hoi|trien lam|trung bay|bieu dien|mua roi|roi nuoc|xiec|hoa nhac|ca nhac|dem nhac|vo dien|vo kich|xem kich|san khau|cheo|cai luong|lien hoan phim|chieu phim|ngay van hoa|24/11|xem gi|choi gi|di dau choi|" +
                    @"events?|festivals?|exhibitions?|shows?|concerts?|performances?|what'?s on|things to do|puppet\w*|circus|theat(re|er)|culture day)\b")]
    private static partial Regex Event();

    [GeneratedRegex(@"\b(kể|chuyện|truyền thuyết|lịch sử|sự tích|legend|story|history|tale)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Story();

    private const string EnglishFood =
        "cafe|café|coffee|pizza|burger|sushi|bbq|eat|eats|eating|food|restaurant|restaurants|drink|dinner|lunch|breakfast|brunch|snack|beer|ice cream|dessert";

    [GeneratedRegex(@"\b(an|uong|(?<!tham\s)quan|nha hang|do an|mon|ca phe|kem|che|bia|pho(?!\s+(co|hue))|bun|banh|xoi|(?<!bao\s)lau|oc|chao|nhau|nem|mi|mien|com|tra sua|nuong|vit|hai san|" + EnglishFood + @")\b")]
    private static partial Regex Food();

    [GeneratedRegex(@"\b(ăn|uống|quán|nhà hàng|đồ ăn|món|cà phê|kem|chè|bia(?!\s+(tiến sĩ|đá))|phở|bún|bánh|xôi|lẩu|ốc|cháo|nhậu|nem|mì|miến|cơm|trà|nướng|vịt|hải sản|pho|" + EnglishFood + @")\b")]
    private static partial Regex FoodAccented();

    [GeneratedRegex(@"\b(gan day|quanh day|xung quanh day|gan toi|gan minh|gan cho (toi|minh)|cho (toi|minh) dang o|near me|nearby|around here|close by|near here|closest|nearest)\b")]
    private static partial Regex NearMe();
}
