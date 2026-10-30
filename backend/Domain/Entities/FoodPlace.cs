namespace Domain.Entities;

/// <summary>
/// Danh bạ quán ăn (nhập từ OpenStreetMap): chỉ dữ liệu — tên, địa chỉ, toạ độ, loại quán, món, giờ — không có bài viết.
/// Khác <see cref="HanoiKnowledge"/> (bài KB đã soát nguồn, có câu chuyện): danh bạ không vào tìm kiếm FTS,
/// chỉ dùng để gợi ý quán gần khách (Application.Services.NearbyPlaces). Một row dùng chung cho vi / en.
/// </summary>
public class FoodPlace
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    /// <summary>"34 Hàng Giấy" — số nhà + phố.</summary>
    public string Address { get; private set; } = string.Empty;
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }
    /// <summary>restaurant / cafe / fast_food / bar / pub / ice_cream / food_court (theo OSM amenity).</summary>
    public string Kind { get; private set; } = string.Empty;
    /// <summary>Nhãn món phân cách "; " theo từ vựng Application.Services.DishCatalog ("phở; phở bò").</summary>
    public string? Dishes { get; private set; }
    /// <summary>Giờ mở cửa dạng "Mo-Su 06:00-22:00" (xem Application.Services.OpeningHours).</summary>
    public string? OpeningHours { get; private set; }
    /// <summary>Ghi công nguồn, vd "© OpenStreetMap contributors (ODbL)".</summary>
    public string Source { get; private set; } = string.Empty;
    /// <summary>Mã ở nguồn ("node/104770283") — nhập lại không trùng.</summary>
    public string SourceRef { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected FoodPlace() { }

    public void Deactivate() => IsActive = false;
}
