using Domain.Entities;
using Domain.Enums;
using Domain.ValueObjects;

namespace Domain.Tests.Entities;

public class ProductDetailTests
{
    private static Product MakeDoll() => Product.Create("Nàng Tấm", "Hà Nội", ProductType.Doll);

    [Theory]
    [InlineData("nang-tam")]
    [InlineData("doll2")]
    [InlineData("a-b-c")]
    public void UpdateDetails_AcceptsValidSlug(string slug)
    {
        var p = MakeDoll();
        p.UpdateDetails(slug: slug);
        Assert.Equal(slug, p.Slug);
    }

    [Theory]
    [InlineData("Nang-Tam")]
    [InlineData("nang tam")]
    [InlineData("nang--tam")]
    [InlineData("-nang")]
    [InlineData("nàng-tấm")]
    public void UpdateDetails_RejectsInvalidSlug(string slug)
    {
        var p = MakeDoll();
        Assert.Throws<ArgumentException>(() => p.UpdateDetails(slug: slug));
    }

    [Fact]
    public void UpdateDetails_RejectsSlugLongerThan80()
    {
        var p = MakeDoll();
        Assert.Throws<ArgumentException>(() => p.UpdateDetails(slug: new string('a', 81)));
    }

    [Fact]
    public void UpdateDetails_EmptyString_ClearsToNull_NullKeepsValue()
    {
        var p = MakeDoll();
        p.UpdateDetails(slug: "nang-tam", storyEn: "Story", stampText: "QUAN HỌ");

        p.UpdateDetails(storyVi: "Chuyện");            // other fields untouched
        Assert.Equal("nang-tam", p.Slug);
        Assert.Equal("Story", p.StoryEn);

        p.UpdateDetails(slug: "", storyEn: "   ");
        Assert.Null(p.Slug);
        Assert.Null(p.StoryEn);
        Assert.Equal("Chuyện", p.StoryVi);
        Assert.Equal("QUAN HỌ", p.StampText);
    }

    [Fact]
    public void UpdateDetails_ValidatesStampTextHeightWeight()
    {
        var p = MakeDoll();
        Assert.Throws<ArgumentException>(() => p.UpdateDetails(stampText: new string('X', 25)));
        Assert.Throws<ArgumentException>(() => p.UpdateDetails(heightCm: 0m));
        Assert.Throws<ArgumentException>(() => p.UpdateDetails(heightCm: 201m));
        Assert.Throws<ArgumentException>(() => p.UpdateDetails(weightGrams: 0));
        Assert.Throws<ArgumentException>(() => p.UpdateDetails(weightGrams: 5001));

        p.UpdateDetails(heightCm: 28.5m, weightGrams: 180);
        Assert.Equal(28.5m, p.HeightCm);
        Assert.Equal(180, p.WeightGrams);

        p.UpdateDetails(clearHeight: true, clearWeight: true);
        Assert.Null(p.HeightCm);
        Assert.Null(p.WeightGrams);
    }

    [Fact]
    public void UpdateDetails_CleansListsAndNullKeepsThem()
    {
        var p = MakeDoll();
        p.UpdateDetails(
            outfitEn: new[] { new OutfitItem(" Nón quai thao ", " "), new OutfitItem("", "ignored") },
            accessories: new[] { new LocalizedText("Lotus", "Hoa sen"), new LocalizedText(" ", "") });

        var outfit = Assert.Single(p.OutfitEn);
        Assert.Equal("Nón quai thao", outfit.Name);
        Assert.Null(outfit.Note);
        Assert.Single(p.Accessories);

        p.UpdateDetails(storyEn: "x");                 // lists untouched
        Assert.Single(p.OutfitEn);

        p.UpdateDetails(outfitEn: Array.Empty<OutfitItem>());
        Assert.Empty(p.OutfitEn);
    }

    [Fact]
    public void AddImage_AppendsWithIncreasingSortOrder()
    {
        var p = MakeDoll();
        var a = p.AddImage("/images/a.webp", "Alt A", "Ảnh A", "Cap", null);
        var b = p.AddImage("/images/b.webp", "Alt B", "Ảnh B");

        Assert.Equal(0, a.SortOrder);
        Assert.Equal(1, b.SortOrder);
        Assert.Equal(p.Id, a.ProductId);
        Assert.NotEqual(Guid.Empty, a.Id);
        Assert.Equal("Cap", a.CaptionEn);
        Assert.Null(a.CaptionVi);
    }

    [Fact]
    public void AddImage_RequiresAltText()
    {
        var p = MakeDoll();
        Assert.Throws<ArgumentException>(() => p.AddImage("/images/a.webp", "", "Ảnh"));
        Assert.Throws<ArgumentException>(() => p.AddImage("/images/a.webp", "Alt", " "));
        Assert.Throws<ArgumentException>(() => p.AddImage(" ", "Alt", "Ảnh"));
        Assert.Throws<ArgumentException>(() => p.AddImage("/images/a.webp", new string('a', 201), "Ảnh"));
    }

    [Fact]
    public void ReorderImages_SetsNewOrder()
    {
        var p = MakeDoll();
        var a = p.AddImage("/a", "a", "a");
        var b = p.AddImage("/b", "b", "b");
        var c = p.AddImage("/c", "c", "c");

        p.ReorderImages(new[] { c.Id, a.Id, b.Id });

        Assert.Equal(0, c.SortOrder);
        Assert.Equal(1, a.SortOrder);
        Assert.Equal(2, b.SortOrder);
    }

    [Fact]
    public void ReorderImages_RejectsWrongIdSet()
    {
        var p = MakeDoll();
        var a = p.AddImage("/a", "a", "a");
        var b = p.AddImage("/b", "b", "b");

        Assert.Throws<ArgumentException>(() => p.ReorderImages(new[] { a.Id }));
        Assert.Throws<ArgumentException>(() => p.ReorderImages(new[] { a.Id, a.Id }));
        Assert.Throws<ArgumentException>(() => p.ReorderImages(new[] { a.Id, Guid.NewGuid() }));
        Assert.Equal(1, b.SortOrder);
    }

    [Fact]
    public void RemoveImage_RenumbersAndRejectsUnknownId()
    {
        var p = MakeDoll();
        var a = p.AddImage("/a", "a", "a");
        var b = p.AddImage("/b", "b", "b");
        var c = p.AddImage("/c", "c", "c");

        p.RemoveImage(a.Id);
        Assert.Equal(2, p.Images.Count);
        Assert.Equal(0, b.SortOrder);
        Assert.Equal(1, c.SortOrder);

        Assert.Throws<ArgumentException>(() => p.RemoveImage(Guid.NewGuid()));
    }
}
