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
    public void Append_NameInsideLongerMentionedName_LinksTheLongerOnly()
    {
        var chunks = new[] { Food("Bún chả Hương Liên – 24 Lê Văn Hưu"), Food("Cửa Hàng Bún Chả Hương Liên – 38 Hàng Buồm") };

        var result = PlaceLinks.Append("- **Cửa Hàng Bún Chả Hương Liên – 38 Hàng Buồm** — bún chả", chunks, "vi");

        result.Should().Contain("[Cửa Hàng Bún Chả Hương Liên]").And.NotContain("Văn%20H%C6%B0u");
        PlaceLinks.Append("**Cửa Hàng Bún Chả Hương Liên** và **Bún chả Hương Liên** (24 Lê Văn Hưu)", chunks, "vi")
            .Should().Contain("[Bún chả Hương Liên]", "nhắc đúng địa chỉ thì vẫn gắn");
    }

    [Fact]
    public void Append_DropsMapLineWrittenByModel()
    {
        // Model chép dòng 📍 của câu trả lời trước trong lịch sử ⇒ trước đây ra 2 dòng chỉ đường.
        var chunks = new[] { Food("Phở Thìn – 13 Lò Đúc") };
        var answer = "Bạn thử **Phở Thìn** nhé!\n\n📍 Chỉ đường: Phở Thìn · © OpenStreetMap contributors";

        var result = PlaceLinks.Append(answer, chunks, "vi");

        result.Split("📍").Should().HaveCount(2, "chỉ còn dòng server gắn");
        result.Should().StartWith("Bạn thử **Phở Thìn** nhé!\n\n📍 Bản đồ: [Phở Thìn](");
        PlaceLinks.Append(answer, Array.Empty<HanoiKnowledgeChunk>(), "vi").Should().Be("Bạn thử **Phở Thìn** nhé!",
            "không có quán để gắn link thì dòng model tự viết cũng bỏ (link model viết không đáng tin)");
        PlaceLinks.StripLine(answer).Should().Be("Bạn thử **Phở Thìn** nhé!");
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
    public void Append_AddressInsideAlley_IsDifferentPlace()
    {
        var chunks = new[] { Food("Cugini – 67 Tô Ngọc Vân"), Food("Thu Garden Cafe – 19 ngõ 67 Tô Ngọc Vân") };

        var result = PlaceLinks.Append("Ghé **Thu Garden Cafe** — 19 ngõ 67 Tô Ngọc Vân nhé.", chunks, "vi");

        result.Should().Contain("[Thu Garden Cafe](").And.NotContain("[Cugini](", "\"ngõ 67 Tô Ngọc Vân\" không phải số 67 Tô Ngọc Vân");
    }

    [Fact]
    public void Append_MatchesAlias()
    {
        var chunks = new[] { new HanoiKnowledgeChunk("Bánh mì Lãn Ông – 2 Lãn Ông", "Q", "A", null, "food", "Bảo Quyên, Bánh mì Lãn Ông") };

        PlaceLinks.Append("Ghé **Bảo Quyên** nhé!", chunks, "vi").Should().Contain("[Bánh mì Lãn Ông](");
    }

    [Fact]
    public void Append_WithOrigin_LinksDirections()
    {
        var chunks = new[] { Food("Phở Thìn – 13 Lò Đúc") };

        var result = PlaceLinks.Append("Ăn Phở Thìn nhé.", chunks, "vi", new NearbyPlaces.Origin("Hồ Gươm", 21.0287, 105.8521));

        result.Should().EndWith("📍 Chỉ đường: [Phở Thìn](https://www.google.com/maps/dir/?api=1&origin=21.0287,105.8521&destination=Ph%E1%BB%9F%20Th%C3%ACn%2C%2013%20L%C3%B2%20%C4%90%C3%BAc%2C%20H%C3%A0%20N%E1%BB%99i)");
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

    [Fact]
    public void Append_DirectoryPlace_AddsOsmAttribution()
    {
        var osm = new HanoiKnowledgeChunk("Nem lụi Huế – 10 Hàng Bông", "Nem lụi Huế", "Quán ăn.", HanoiKnowledgeChunk.OsmSource, "food");

        PlaceLinks.Append("Thử **Nem lụi Huế** nhé.", new[] { osm }, "vi")
            .Should().Contain("[Nem lụi Huế](").And.EndWith(" · © OpenStreetMap contributors");
        PlaceLinks.Append("Thử **Phở Thìn**.", new[] { Food("Phở Thìn – 13 Lò Đúc") }, "vi")
            .Should().NotContain("OpenStreetMap");
    }
}
