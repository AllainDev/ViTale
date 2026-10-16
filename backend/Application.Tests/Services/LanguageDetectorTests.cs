using Application.Services;

namespace Application.Tests.Services;

public class LanguageDetectorTests
{
    [Theory]
    // Các câu khách thật gõ (feedback lẫn Anh – Việt, 10/2026)
    [InlineData("ke chuyen ho guom di", "vi")]
    [InlineData("an gi ngon gan ho guom", "vi")]
    [InlineData("quan pho nao ngon o pho co", "vi")]
    [InlineData("Ăn phở ở đâu ngon?", "vi")]
    [InlineData("Kể chuyện Thánh Gióng", "vi")]
    [InlineData("Hồ Gươm ở đâu?", "vi")]
    [InlineData("cam on ban nhe", "vi")]
    [InlineData("Where can I try bún chả?", "en")]
    [InlineData("Tell me the story of Văn Miếu and Hồ Gươm", "en")]
    [InlineData("What should I eat near Hoan Kiem Lake?", "en")]
    [InlineData("Is the Mausoleum open on Monday?", "en")]
    [InlineData("best pho in the Old Quarter", "en")]
    [InlineData("ok", null)]
    [InlineData("pho", null)]
    [InlineData("😀", null)]
    public void Detect(string message, string? expected)
    {
        LanguageDetector.Detect(message).Should().Be(expected);
    }
}
