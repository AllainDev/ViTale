namespace Domain.Enums;

/// <summary>
/// V3-10 (E5): loại điểm đến — quyết định bán kính mặc định + hiển thị trên bản đồ.
/// Lưu DB dạng chuỗi thường ("spot"|"complex"|"town"|"vast") + CHECK constraint.
/// </summary>
public enum PlaceType
{
    /// <summary>Một địa điểm cụ thể (đình, chùa, bảo tàng). Bán kính mặc định 150 m.</summary>
    Spot,
    /// <summary>Cụm nhiều điểm gần nhau (khu phố cổ, công viên lớn). 400 m.</summary>
    Complex,
    /// <summary>Một thị trấn / thị xã / quận. 1500 m.</summary>
    Town,
    /// <summary>Vùng rộng (Cao nguyên đá, Vịnh). 3000 m.</summary>
    Vast,
}

public static class PlaceTypeExtensions
{
    /// <summary>Bán kính mặc định theo loại (khi tạo không truyền radius).</summary>
    public static int DefaultRadiusMeters(this PlaceType t) => t switch
    {
        PlaceType.Spot => 150,
        PlaceType.Complex => 400,
        PlaceType.Town => 1500,
        PlaceType.Vast => 3000,
        _ => 150,
    };

    public static string ToDb(this PlaceType t) => t switch
    {
        PlaceType.Spot => "spot",
        PlaceType.Complex => "complex",
        PlaceType.Town => "town",
        PlaceType.Vast => "vast",
        _ => "spot",
    };

    public static PlaceType FromDb(string? value) => value switch
    {
        "spot" => PlaceType.Spot,
        "complex" => PlaceType.Complex,
        "town" => PlaceType.Town,
        "vast" => PlaceType.Vast,
        _ => PlaceType.Spot,
    };
}
