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
    public void ForSpeech_DropsSourcesCitationsAndBareDomains()
    {
        var md = "Áo tứ thân không có tay áo[1]. Sau năm 1934 lui về lễ phục (Nguồn: Wikipedia). Xem thêm wikipedia.org nhé. Nguồn: vi.wikipedia.org/wiki/Áo_tứ_thân\nSource: [Wiki](https://en.wikipedia.org)";

        SpeechText.ForSpeech(md).Should().Be("Áo tứ thân không có tay áo. Sau năm 1934 lui về lễ phục. Xem thêm nhé.");
    }

    [Fact]
    public void ForSpeech_SourceOnlyChunk_ReturnsEmpty()
    {
        // Frontend gửi TTS theo từng câu ⇒ câu cuối thường chỉ còn dòng nguồn.
        SpeechText.ForSpeech("Nguồn: vi.wikipedia.org/wiki/Áo_tứ_thân").Should().BeEmpty();
    }

    [Fact]
    public void ForSpeech_OnlyTagsAndLinks_ReturnsEmpty()
    {
        SpeechText.ForSpeech("[SMILE] https://example.com").Should().BeEmpty();
    }

    [Fact]
    public void ForSpeech_DropsMapLinkLine()
    {
        var md = "Ghé **Phở Thìn** nhé! [SMILE]\n\n📍 Bản đồ: [Phở Thìn](https://www.google.com/maps/search/?api=1&query=Ph%E1%BB%9F)";

        SpeechText.ForSpeech(md).Should().Be("Ghé Phở Thìn nhé!");
    }

    [Fact]
    public void ForSpeech_DropsDishImageLine()
    {
        var md = "Ăn **phở** nhé!\n\n🍽 [![phở](/dishes/pho.webp \"Phở — Ảnh: Andy Li, CC0, Wikimedia Commons\")](https://commons.wikimedia.org/wiki/File:X.jpg)";

        SpeechText.ForSpeech(md).Should().Be("Ăn phở nhé!");
    }
}
