using System.Text.RegularExpressions;

namespace Application.Services;

/// <summary>Đoán ý định câu hỏi bằng từ khoá — đủ cho chọn KB / nhiệt độ / quán gần, không cần gọi model.</summary>
public static partial class QueryIntent
{
    /// <summary>Muốn nghe chuyện / lịch sử ⇒ ưu tiên bài history/culture, giảm temperature cho bớt bịa.</summary>
    public static bool IsStory(string? message) => !string.IsNullOrEmpty(message) && Story().IsMatch(message);

    /// <summary>Hỏi ăn uống (so trên chữ đã bỏ dấu ⇒ khách gõ không dấu vẫn nhận).</summary>
    public static bool IsFood(string? message) => !string.IsNullOrEmpty(message) && Food().IsMatch(PlaceLinks.Fold(message));

    /// <summary>"Gần đây", "near me"… — cần vị trí của khách.</summary>
    public static bool IsNearMe(string? message) => !string.IsNullOrEmpty(message) && NearMe().IsMatch(PlaceLinks.Fold(message));

    [GeneratedRegex(@"\b(kể|chuyện|truyền thuyết|lịch sử|sự tích|legend|story|history|tale)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Story();

    [GeneratedRegex(@"\b(an|uong|quan|nha hang|do an|mon|ca phe|cafe|coffee|kem|che|bia|pho|bun|banh|xoi|lau|oc|chao|nhau|nem|mi|mien|com|tra sua|nuong|vit|hai san|pizza|burger|sushi|bbq|eat|eats|eating|food|restaurant|restaurants|drink|dinner|lunch|breakfast|brunch|snack|beer|ice cream|dessert)\b")]
    private static partial Regex Food();

    [GeneratedRegex(@"\b(gan day|quanh day|xung quanh day|gan toi|gan minh|gan cho (toi|minh)|cho (toi|minh) dang o|near me|nearby|around here|close by|near here|closest|nearest)\b")]
    private static partial Regex NearMe();
}
