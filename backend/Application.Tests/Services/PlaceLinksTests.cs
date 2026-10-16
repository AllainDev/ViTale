using Application.DTOs;
using Application.Services;

namespace Application.Tests.Services;

public class PlaceLinksTests
{
    private static HanoiKnowledgeChunk Food(string topic) => new(topic, "Q", "A", null, "food");

    [Fact]
    public void Append_LinksOnlyPlacesMentionedInAnswer()
    {
        var chunks = new[] { Food("Phở Thìn – 13 Lò Đúc"), Food("Bún Chả Hương Liên – 24 Lê Văn Hưu") };

        var result = PlaceLinks.Append("Bạn thử **pho thin** nhé! [SMILE]", chunks, "vi");

        result.Should().EndWith("\n\n📍 Bản đồ: [Phở Thìn](https://www.google.com/maps/search/?api=1&query=Ph%E1%BB%9F%20Th%C3%ACn%2C%2013%20L%C3%B2%20%C4%90%C3%BAc%2C%20H%C3%A0%20N%E1%BB%99i)");
        result.Should().NotContain("Hương Liên");
    }

    [Fact]
    public void Append_MatchesByAddress_WhenModelRenamesPlace()
    {
        var chunks = new[] { Food("Phở Bát Đàn – 49 Bát Đàn"), Food("Miến lươn Chân Cầm – 1 Chân Cầm") };

        var result = PlaceLinks.Append("**Phở Gia Truyền** — 49 Bát Đàn. Còn miến lươn ở 21 Chân Cầm.", chunks, "vi");

        result.Should().Contain("[Phở Bát Đàn](");
        result.Should().NotContain("Miến lươn Chân Cầm](", "\"21 Chân Cầm\" không phải \"1 Chân Cầm\"");
    }

    [Fact]
    public void Append_IgnoresNonPlaceChunks()
    {
        var chunks = new[]
        {
            new HanoiKnowledgeChunk("Hồ Gươm – Hoan Kiem Lake", "Q", "A", null, "history"),
            Food("Bánh cuốn Thanh Trì"),
        };

        const string answer = "Hồ Gươm và bánh cuốn Thanh Trì.";

        PlaceLinks.Append(answer, chunks, "vi").Should().BeSameAs(answer);
    }

    [Fact]
    public void Append_UsesEnglishLabel()
    {
        var result = PlaceLinks.Append("Try Phở Thìn.", new[] { Food("Phở Thìn – 13 Lò Đúc") }, "en");

        result.Should().Contain("📍 Map: [Phở Thìn](");
    }
}
