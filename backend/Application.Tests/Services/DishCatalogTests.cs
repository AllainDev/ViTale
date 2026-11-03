using Application.DTOs;
using Application.Services;

namespace Application.Tests.Services;

public class DishCatalogTests
{
    private static HanoiKnowledgeChunk Place(string topic, string answer, string? dishes) =>
        new(topic, "Q", answer, null, "food", Dishes: dishes);

    [Fact]
    public void EveryKey_MatchesItsOwnPattern_AndBroaderKeysExist()
    {
        // Quán lưu đúng nhãn ở cột dishes ⇒ nhãn phải tự khớp mẫu của nó, nếu không quán không bao giờ được chọn.
        var keys = DishCatalog.All.Select(d => d.Key).ToHashSet();
        foreach (var d in DishCatalog.All)
        {
            d.Pattern.IsMatch(d.Key).Should().BeTrue($"nhãn \"{d.Key}\" phải khớp mẫu của nó");
            d.Broader.Where(b => !keys.Contains(b)).Should().BeEmpty($"nhãn khái quát của \"{d.Key}\" phải có trong từ vựng");
        }
        keys.Should().HaveCount(DishCatalog.All.Count, "không trùng nhãn");
    }

    [Theory]
    [InlineData("quán nem nướng ở đâu ngon?", "nem nướng")]
    [InlineData("gần đây có nem lụi không", "nem nướng")]
    [InlineData("ăn nem rán ở đâu", "nem rán")]
    [InlineData("nem cua bể ngon", "nem cua bể")]
    [InlineData("where can I get fresh spring rolls", "nem cuốn")]
    [InlineData("phở gà ở đâu", "phở gà")]
    [InlineData("bún ốc gần Hồ Gươm", "bún ốc")]
    [InlineData("cà phê trứng ngon", "cà phê trứng")]
    public void Asked_DropsBroaderKeys_WhenSpecificDishNamed(string message, string key)
    {
        DishCatalog.Asked(message).Select(d => d.Key).Should().Equal(key);
    }

    [Theory]
    [InlineData("quán nem nào ngon", "nem")]
    [InlineData("ăn phở ở phố cổ", "phở")]
    [InlineData("pho near Hoan Kiem", "phở")]
    [InlineData("bánh mì gần đây", "bánh mì")]
    [InlineData("Paolo pizzeria", "pizza")]
    public void Asked_GeneralDish(string message, string key)
    {
        DishCatalog.Asked(message).Select(d => d.Key).Should().Equal(key);
    }

    [Theory]
    [InlineData("Ăn gì ở phố cổ?")]
    [InlineData("Phố Huế có gì")]
    [InlineData("Quốc Tử Giám ở đâu")]
    [InlineData("kem caramen")]
    public void Asked_NoFalseDish(string message)
    {
        DishCatalog.Asked(message).Where(d => d.Key is not "kem").Should().BeEmpty();
    }

    [Theory]
    [InlineData("bún chả miếng ở đâu", "miến")]
    [InlineData("quán ở phố Lương Văn Can", "lươn")]
    [InlineData("bạn nên kiểm tra giờ trên Google Maps", "trà")]
    [InlineData("tra cứu giờ mở cửa", "trà")]
    public void Asked_LongerWordIsNotDish(string message, string key)
    {
        DishCatalog.Asked(message).Select(d => d.Key).Should().NotContain(key);
    }

    [Fact]
    public void Asked_HandlesDecomposedDiacritics()
    {
        // Bàn phím iOS / macOS có thể gửi "phở" dạng dấu tách rời (NFD).
        DishCatalog.Asked("ăn phở ở đâu".Normalize(System.Text.NormalizationForm.FormD))
            .Select(d => d.Key).Should().Equal("phở");
    }

    [Fact]
    public void Serves_UsesDishesColumn_NotPassingMentionsInArticle()
    {
        // Lỗi 29/10: hỏi "nem nướng" ⇒ trả quán bún chả có nem rán vì mẫu "\bnem\b" khớp chữ trong bài.
        var bunCha = Place("Bún chả Hương Liên – 24 Lê Văn Hưu", "Bún chả, nem cua bể.", "bún chả; bún; nem cua bể; nem rán; nem");
        var nemNuong = Place("Nem lụi Huế – 10 Phố X", "Quán ăn.", "nem nướng; nem; nướng");
        var wanted = DishCatalog.Asked("quán nem nướng");

        DishCatalog.Serves(bunCha, wanted).Should().BeFalse();
        DishCatalog.Serves(nemNuong, wanted).Should().BeTrue();
        DishCatalog.Serves(bunCha, DishCatalog.Asked("ăn nem ở đâu")).Should().BeTrue("hỏi chung \"nem\" thì quán nem rán vẫn tính");
    }

    [Theory]
    [InlineData("nem; nem nướng; nướng; món việt", "nem nướng")]
    [InlineData("bún; bún chả; nem; nem rán; nem cua bể; michelin", "bún chả; nem cua bể; michelin")]
    [InlineData("món việt", "món việt")]
    public void Specific_DropsBroaderAndGenericLabels(string dishes, string expected)
    {
        DishCatalog.Specific(dishes).Should().Be(expected);
    }

    [Fact]
    public void Serves_FallsBackToArticleText_WhenNoDishesColumn()
    {
        var place = Place("Phở Thìn – 13 Lò Đúc", "Phở bò tái lăn.", null);
        DishCatalog.Serves(place, DishCatalog.Asked("ăn phở")).Should().BeTrue();
    }
}
