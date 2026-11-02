using Application.Services;

namespace Application.Tests.Services;

public class DishImagesTests
{
    [Fact]
    public void Append_AskedDishFirst_ThenDishesInAnswerOrder()
    {
        var result = DishImages.Append("Gần bạn có **Bún chả Đắc Kim**, đi thêm chút có phở và bánh cuốn.", "gần đây có quán bánh cuốn không", "vi");

        var line = result.Split('\n').Last();
        line.Should().StartWith("🍽 [![bánh cuốn](/dishes/banh-cuon.webp \"Bánh cuốn — Ảnh: ");
        line.IndexOf("![bún chả]", StringComparison.Ordinal).Should().BeLessThan(line.IndexOf("![phở]", StringComparison.Ordinal));
        line.Should().Contain("](https://commons.wikimedia.org/wiki/File:", "bấm ảnh mở trang gốc — ghi công theo giấy phép");
    }

    [Fact]
    public void Append_EncodesParenthesesInCommonsUrl()
    {
        // ảnh bún chả: "…_(tháng_7_năm_2018)_(1).jpg" — ")" chưa mã hoá sẽ đóng link markdown giữa chừng
        var line = DishImages.Append("Ăn bún chả nhé.", "ăn bún chả ở đâu", "vi").Split('\n').Last();

        var url = System.Text.RegularExpressions.Regex.Match(line, @"\]\((https://commons[^)]*)\)").Groups[1].Value;
        url.Should().EndWith(".jpg").And.Contain("%281%29");
    }

    [Fact]
    public void Append_DropsBroaderDish_AndCapsAtThree()
    {
        var result = DishImages.Append("Có nem nướng, phở, bún chả, bánh mì, xôi.", "ăn gì ngon", "vi");

        var line = result.Split('\n').Last();
        line.Should().NotContain("![nướng]").And.NotContain("![nem]");
        line.Split("![").Length.Should().Be(4, "tối đa 3 ảnh");
        line.Should().StartWith("🍽 [![nem nướng]");
    }

    [Fact]
    public void Append_NotFoodQuestion_ReturnsAnswerUnchanged()
    {
        const string answer = "Văn Miếu xây năm 1070, gần đó có quán phở.";

        DishImages.Append(answer, "kể chuyện Văn Miếu", "vi").Should().BeSameAs(answer);
    }

    [Fact]
    public void Append_IgnoresDishWordsInMapLine()
    {
        var answer = "Ghé quán này nhé!\n\n📍 Bản đồ: [Bún Chả Hương Liên](https://www.google.com/maps/search/?api=1&query=x)";

        DishImages.Append(answer, "ăn trưa ở đâu", "vi").Should().BeSameAs(answer);
    }

    [Fact]
    public void Append_English_UsesPhotoCaption()
    {
        DishImages.Append("Try the egg coffee — cà phê trứng is a Hanoi classic.", "where to drink coffee", "en")
            .Should().Contain("![cà phê trứng](/dishes/ca-phe-trung.webp \"Cà phê trứng — Photo: ");
    }

    [Fact]
    public void StripLine_RemovesImageLineOnly()
    {
        var withImages = DishImages.Append("Ăn phở nhé!\n\n📍 Bản đồ: [Phở Thìn](u)", "ăn phở ở đâu", "vi");

        DishImages.StripLine(withImages).Should().Be("Ăn phở nhé!\n\n📍 Bản đồ: [Phở Thìn](u)");
    }

    [Fact]
    public void EveryImageKey_IsCatalogDish_AndFileExists()
    {
        var keys = DishImages.Keys.ToList();
        keys.Should().BeSubsetOf(DishCatalog.All.Select(d => d.Key));
        keys.Should().HaveCountGreaterThan(30);

        var publicDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../frontend/public"));
        foreach (var k in keys)
        {
            var file = DishImages.Append($"{k}", $"ăn {k}", "vi");
            var path = System.Text.RegularExpressions.Regex.Match(file, @"\((/dishes/[^ ]+\.webp)").Groups[1].Value;
            File.Exists(publicDir + path).Should().BeTrue($"ảnh của \"{k}\" phải có trong frontend/public");
        }
    }
}
