namespace Application.Services;

/// <summary>
/// Phân loại User-Agent thành 3 mã thấp (lowercase) để lưu làm prop sự kiện analytics:
/// thiết bị (mobile|tablet|desktop), HĐH (ios|android|windows|macos|linux|other),
/// trình duyệt (zalo|facebook|instagram|edge|samsung|firefox|chrome|safari|other).
/// Không lưu UA thô. Kiểm tra theo thứ tự ưu tiên: trình duyệt trong app trước
/// (UA Zalo/Facebook cũng chứa "Safari"/"Chrome"), iPad trước macOS, Android trước Linux.
/// </summary>
public static class UserAgentParser
{
    public static (string Device, string Os, string Browser) Parse(string? userAgent)
    {
        var ua = userAgent ?? string.Empty;
        return (Device(ua), Os(ua), Browser(ua));
    }

    private static string Device(string ua)
    {
        if (Has(ua, "iPad") || (Has(ua, "Android") && !Has(ua, "Mobile"))) return "tablet";
        if (Has(ua, "Mobile") || Has(ua, "iPhone") || Has(ua, "Android")) return "mobile";
        return "desktop";
    }

    private static string Os(string ua)
    {
        if (Has(ua, "iPhone") || Has(ua, "iPad") || Has(ua, "iOS")) return "ios";
        if (Has(ua, "Android")) return "android";
        if (Has(ua, "Windows")) return "windows";
        if (Has(ua, "Macintosh")) return "macos";
        if (Has(ua, "Linux")) return "linux";
        return "other";
    }

    private static string Browser(string ua)
    {
        if (Has(ua, "Zalo")) return "zalo";
        if (Has(ua, "FBAN") || Has(ua, "FBAV")) return "facebook";
        if (Has(ua, "Instagram")) return "instagram";
        if (Has(ua, "Edg/") || Has(ua, "EdgA/") || Has(ua, "EdgiOS/")) return "edge";
        if (Has(ua, "SamsungBrowser")) return "samsung";
        if (Has(ua, "Firefox/") || Has(ua, "FxiOS/")) return "firefox";
        if (Has(ua, "Chrome/") || Has(ua, "CriOS/")) return "chrome";
        if (Has(ua, "Safari/")) return "safari";
        return "other";
    }

    private static bool Has(string ua, string token) =>
        ua.Contains(token, StringComparison.OrdinalIgnoreCase);
}
