using Domain.Entities;
using Domain.Enums;

namespace Domain.Tests.Entities;

/// <summary>P03a — mỗi Product có tối đa 1 Model (Character) qua <see cref="Product.ModelId"/>.</summary>
public class ProductModelLinkTests
{
    private static Product MakeDoll(string name = "Doll") =>
        Product.Create(name, "Hà Nội", ProductType.Doll);

    [Fact]
    public void SetModel_Null_ClearsLink()
    {
        var p = MakeDoll();
        p.SetModel(Guid.NewGuid());
        Assert.NotNull(p.ModelId);

        p.SetModel(null);
        Assert.Null(p.ModelId);
    }

    [Fact]
    public void SetModel_NonNull_SetsModelId()
    {
        var p = MakeDoll();
        var id = Guid.NewGuid();
        p.SetModel(id);
        Assert.Equal(id, p.ModelId);
    }

    [Fact]
    public void SetModel_CanReplaceExistingModel()
    {
        var p = MakeDoll();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        p.SetModel(first);
        p.SetModel(second);
        Assert.Equal(second, p.ModelId);
    }
}