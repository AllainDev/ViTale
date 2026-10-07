using Domain.Entities;

namespace Domain.Tests.Entities;

/// <summary>V07: model 3D tạo rỗng, cập nhật tham số hiển thị, gắn file.</summary>
public class CharacterTests
{
    [Fact]
    public void CreateEmpty_HasNoFile()
    {
        var c = Character.CreateEmpty("  Nàng Tấm  ", null, null, "");
        Assert.Equal("Nàng Tấm", c.Name);
        Assert.False(c.HasFile);
        Assert.Equal(2.0, c.ModelScale);
        Assert.Equal(-1.2, c.ModelPositionY);
    }

    [Fact]
    public void UpdateDetails_ScaleZero_Throws()
    {
        var c = Character.CreateEmpty("Model", null, null, "");
        Assert.Throws<ArgumentException>(() => c.UpdateDetails("Model", null, null, "", 0, 0));
    }

    [Fact]
    public void UpdateDetails_PositionOutOfRange_Throws()
    {
        var c = Character.CreateEmpty("Model", null, null, "");
        Assert.Throws<ArgumentException>(() => c.UpdateDetails("Model", null, null, "", 1, 6));
    }

    [Fact]
    public void AttachFile_SetsHasFile()
    {
        var c = Character.CreateEmpty("Model", null, null, "");
        var now = DateTime.UtcNow;
        c.AttachFile("https://r2.example/models/a.glb", "models/a.glb", 1024, now);
        Assert.True(c.HasFile);
        Assert.Equal("models/a.glb", c.ModelKey);
        Assert.Equal(1024, c.ModelSizeBytes);
        Assert.Equal(now, c.ModelUploadedAt);
    }

    [Fact]
    public void AttachFile_ZeroSize_Throws()
    {
        var c = Character.CreateEmpty("Model", null, null, "");
        Assert.Throws<ArgumentException>(() => c.AttachFile("https://x/a.glb", "a.glb", 0, DateTime.UtcNow));
    }
}
