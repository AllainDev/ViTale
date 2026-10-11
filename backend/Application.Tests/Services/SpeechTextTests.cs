using Application.Services;

namespace Application.Tests.Services;

public class SpeechTextTests
{
    [Fact]
    public void ForSpeech_StripsMarkdownTagsAndUrls()
    {
        var md = "**Hồ Gươm** gắn với *Lê Lợi*. [WAVE]\n\n※ Lưu ý: xem [TripAdvisor](https://tripadvisor.com) hoặc https://maps.google.com nhé!";

        SpeechText.ForSpeech(md).Should().Be("Hồ Gươm gắn với Lê Lợi. Lưu ý: xem TripAdvisor hoặc nhé!");
    }

    [Fact]
    public void ForSpeech_TurnsListsAndTablesIntoPausedSentences()
    {
        var md = "## Gợi ý\n- Tháp Rùa\n- Cầu Thê Húc\n\n| Món | Giá |\n|---|---|\n| Phở | 50k |";

        SpeechText.ForSpeech(md).Should().Be("Gợi ý. Tháp Rùa. Cầu Thê Húc. Món, Giá. Phở, 50k.");
    }

    [Fact]
    public void ForSpeech_CapsLengthAtSentenceBoundary()
    {
        var md = string.Concat(Enumerable.Repeat("Hà Nội rất đẹp. ", 400));

        var result = SpeechText.ForSpeech(md);

        result.Length.Should().BeLessThanOrEqualTo(SpeechText.MaxChars);
        result.Should().EndWith(".");
    }

    [Fact]
    public void ForSpeech_OnlyTagsAndLinks_ReturnsEmpty()
    {
        SpeechText.ForSpeech("[SMILE] https://example.com").Should().BeEmpty();
    }
}
