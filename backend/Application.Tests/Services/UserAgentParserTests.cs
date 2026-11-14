using Application.Services;
using Xunit;

namespace Application.Tests.Services;

public class UserAgentParserTests
{
    public static IEnumerable<object?[]> Cases()
    {
        yield return new object?[] { "Mozilla/5.0 (iPhone; CPU iPhone OS 17_4 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Mobile/15E148 Safari/604.1", "mobile", "ios", "safari" };
        yield return new object?[] { "Mozilla/5.0 (Linux; Android 14; SM-S918B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Mobile Safari/537.36", "mobile", "android", "chrome" };
        yield return new object?[] { "Mozilla/5.0 (Linux; Android 13; SM-S911B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36 Zalo android/12100503 ZaloTheme/light ZaloLanguage/vi", "mobile", "android", "zalo" };
        yield return new object?[] { "Mozilla/5.0 (iPhone; CPU iPhone OS 17_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Mobile/15E148 [FBAN/FBIOS;FBAV/450.0.0.38.108;FBBV/540000000;FBDV/iPhone14,2;FBMD/iPhone;FBSN/iOS;FBSV/17.1;FBSS/3;FBID/phone;FBLC/vi_VN;FBOP/5]", "mobile", "ios", "facebook" };
        yield return new object?[] { "Mozilla/5.0 (iPhone; CPU iPhone OS 17_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Mobile/15E148 Instagram 320.0.0.0 (iPhone14,2; iOS 17_1; vi_VN)", "mobile", "ios", "instagram" };
        yield return new object?[] { "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36 Edg/124.0.0.0", "desktop", "windows", "edge" };
        yield return new object?[] { "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36", "desktop", "windows", "chrome" };
        yield return new object?[] { "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Safari/605.1.15", "desktop", "macos", "safari" };
        yield return new object?[] { "Mozilla/5.0 (iPad; CPU OS 17_4 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Mobile/15E148 Safari/604.1", "tablet", "ios", "safari" };
        yield return new object?[] { "Mozilla/5.0 (Linux; Android 13; SM-X710) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36", "tablet", "android", "chrome" };
        yield return new object?[] { "Mozilla/5.0 (Linux; Android 14; SM-S918B) AppleWebKit/537.36 (KHTML, like Gecko) SamsungBrowser/24.0 Chrome/117.0.0.0 Mobile Safari/537.36", "mobile", "android", "samsung" };
        yield return new object?[] { "Mozilla/5.0 (X11; Linux x86_64; rv:125.0) Gecko/20100101 Firefox/125.0", "desktop", "linux", "firefox" };
        yield return new object?[] { "Mozilla/5.0 (iPhone; CPU iPhone OS 17_4 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) CriOS/124.0.6367.88 Mobile/15E148 Safari/604.1", "mobile", "ios", "chrome" };
        yield return new object?[] { "Mozilla/5.0 (iPhone; CPU iPhone OS 17_4 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) FxiOS/125.0 Mobile/15E148 Safari/605.1.15", "mobile", "ios", "firefox" };
        yield return new object?[] { "Mozilla/5.0 (Linux; Android 14; SM-S918B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124 Mobile Safari/537.36 EdgA/124.0", "mobile", "android", "edge" };
        yield return new object?[] { "Mozilla/5.0 (iPhone; CPU iPhone OS 17_4 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 EdgiOS/124 Mobile/15E148 Safari/605.1.15", "mobile", "ios", "edge" };
        yield return new object?[] { "", "desktop", "other", "other" };
        yield return new object?[] { null, "desktop", "other", "other" };
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Parse_ReturnsDeviceOsBrowser(string? userAgent, string device, string os, string browser)
    {
        var (d, o, b) = UserAgentParser.Parse(userAgent);

        d.Should().Be(device);
        o.Should().Be(os);
        b.Should().Be(browser);
    }
}
