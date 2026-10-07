using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Tests.Entities;

/// <summary>V3-10: bán kính 50–5000, mặc định theo loại, điều kiện xuất bản.</summary>
public class CheckpointTests
{
    private static Checkpoint Make(int radius = 150) => Checkpoint.Create("Hồ Gươm", 21.0288m, 105.8525m, radius, "Hà Nội");

    [Theory]
    [InlineData(49)]
    [InlineData(5001)]
    public void Create_RadiusOutOfRange_Throws(int radius)
    {
        var ex = Assert.Throws<AppException>(() => Make(radius));
        Assert.Equal(AppErrors.RadiusOutOfRange, ex.Code);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(5000)]
    public void Create_RadiusAtBounds_Ok(int radius) => Assert.Equal(radius, Make(radius).Radius);

    [Fact]
    public void UpdateRadius_OutOfRange_Throws()
    {
        var cp = Make();
        Assert.Throws<AppException>(() => cp.UpdateRadius(49));
        cp.UpdateRadius(5000);
        Assert.Equal(5000, cp.Radius);
    }

    [Fact]
    public void Create_OutsideVietnam_Throws()
    {
        var ex = Assert.Throws<AppException>(() => Checkpoint.Create("Paris", 48.85m, 2.35m, 150, "FR"));
        Assert.Equal(AppErrors.CoordinatesOutOfRange, ex.Code);
    }

    [Theory]
    [InlineData(PlaceType.Spot, 150)]
    [InlineData(PlaceType.Complex, 400)]
    [InlineData(PlaceType.Town, 1500)]
    [InlineData(PlaceType.Vast, 3000)]
    public void DefaultRadius_ByPlaceType(PlaceType type, int expected) => Assert.Equal(expected, type.DefaultRadiusMeters());

    [Fact]
    public void PlaceType_DbRoundTrip_IsLowercase()
    {
        Assert.Equal("vast", PlaceType.Vast.ToDb());
        Assert.Equal(PlaceType.Complex, PlaceTypeExtensions.FromDb("complex"));
    }

    [Fact]
    public void Publish_WithoutImage_Throws()
    {
        var cp = Make();
        cp.UpdateContent(storyEn: "Story", storyVi: "Chuyện");
        var ex = Assert.Throws<AppException>(() => cp.Publish("HN"));
        Assert.Equal(AppErrors.DestinationIncomplete, ex.Code);
        Assert.False(cp.IsPublished);
    }

    [Fact]
    public void Publish_WithoutProvince_Throws()
    {
        var cp = Make();
        cp.UpdateContent(storyEn: "Story", storyVi: "Chuyện");
        cp.Images.Add(CheckpointImage.Create(cp.Id, "destinations/a.jpg", 800, 600, "Ảnh: ViTale", "CC BY 4.0"));
        Assert.Throws<AppException>(() => cp.Publish());
    }

    [Fact]
    public void Publish_Complete_Succeeds_AndUnpublish()
    {
        var cp = Make();
        cp.UpdateContent(storyEn: "Story", storyVi: "Chuyện");
        cp.Images.Add(CheckpointImage.Create(cp.Id, "destinations/a.jpg", 800, 600, "Ảnh: ViTale", "CC BY 4.0"));
        cp.Publish("HN");
        Assert.True(cp.IsPublished);
        cp.Unpublish();
        Assert.False(cp.IsPublished);
    }
}
