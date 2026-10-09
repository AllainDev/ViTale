namespace Application.DTOs;

public class GamificationStatusResponse
{
    public int TotalXp { get; set; }
    public int CurrentLevel { get; set; }
    public int CheckinsCount { get; set; }
    public int StampsUnlocked { get; set; }
    public int BadgesEarned { get; set; }
    public int NextLevelXp { get; set; }
    public List<StampDetail> Stamps { get; set; } = new();
    public List<DollDetail> OwnedDolls { get; set; } = new();
    /// <summary>V3-13: ngày cấp hộ chiếu = ngày tạo traveler.</summary>
    public DateTime MemberSince { get; set; }
    /// <summary>V3-13: lần chat đầu (null = chưa chat) — tem "Gặp Nàng Tấm".</summary>
    public DateTime? FirstChatAt { get; set; }
}

public class StampDetail
{
    public Guid CheckpointId { get; set; }
    public string? CheckpointName { get; set; }
    public DateTime UnlockedAt { get; set; }
    public bool HasDollBonus { get; set; }
}

public class DollDetail
{
    public Guid Id { get; set; }
    public string Region { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime ClaimedAt { get; set; }
}

