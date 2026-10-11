using System;

namespace Application.DTOs;

public class NearbyGamificationCheckpointDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public double DistanceMeters { get; set; }
    public string? StoryAssetUrl { get; set; }
    public bool IsVisited { get; set; }
    public bool HasDollBonus { get; set; }
    public bool RegionDollOwned { get; set; }

    /// <summary>V21: mã tỉnh 34 đơn vị (HN/HCM/DN/KH/…) để ghim điểm đúng tỉnh trên bản đồ.</summary>
    public string? ProvinceCode { get; set; }

    /// <summary>Bán kính check-in (m) — bản đồ hộ chiếu dùng để báo "đủ gần".</summary>
    public int RadiusMeters { get; set; }

    /// <summary>P10: bản tiếng Việt của tên (thiếu dùng Name).</summary>
    public string? NameVi { get; set; }
}
