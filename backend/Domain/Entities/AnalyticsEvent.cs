using System.Text.Json;

namespace Domain.Entities;

/// <summary>
/// V3-19: sự kiện hành vi ẩn danh cho phễu / khách / check-in bị từ chối. Không lưu IP, không PII:
/// chỉ tên trong danh sách cho phép + vài khoá props ngắn. Dọn sau 90 ngày (MaintenanceCleanupService).
/// </summary>
public class AnalyticsEvent
{
    public static readonly IReadOnlySet<string> AllowedNames = new HashSet<string>
    {
        "guide_open", "demo_question", "login", "unlock", "chat_message", "destination_open", "checkin_attempt",
    };

    /// <summary>Khoá props cho phép — giá trị chỉ là mã ngắn (≤ 40 ký tự), không nhận văn bản tự do.</summary>
    public static readonly IReadOnlySet<string> AllowedPropKeys = new HashSet<string>
    {
        "mode", "result", "reason", "province", "device", "source",
    };

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Guid? TravelerId { get; private set; }
    public string SessionId { get; private set; } = string.Empty;
    public string? Lang { get; private set; }
    public string? Country { get; private set; }
    public string Props { get; private set; } = "{}";
    public DateTime CreatedAt { get; private set; }

    private AnalyticsEvent() { }

    /// <summary>Trả null khi tên không nằm trong danh sách cho phép. Props lạ / quá dài bị bỏ.</summary>
    public static AnalyticsEvent? TryCreate(string? name, string? sessionId, Guid? travelerId, string? lang, string? country,
        IDictionary<string, string?>? props, DateTime now)
    {
        if (name is null || !AllowedNames.Contains(name)) return null;
        var clean = (props ?? new Dictionary<string, string?>())
            .Where(p => AllowedPropKeys.Contains(p.Key) && !string.IsNullOrWhiteSpace(p.Value) && p.Value!.Length <= 40)
            .ToDictionary(p => p.Key, p => p.Value!);
        return new AnalyticsEvent
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            TravelerId = travelerId,
            SessionId = Clip(sessionId, 64) ?? string.Empty,
            Lang = lang is "en" or "vi" ? lang : null,
            Country = country is { Length: 2 } c && c.All(char.IsAsciiLetter) ? c.ToUpperInvariant() : null,
            Props = JsonSerializer.Serialize(clean),
            CreatedAt = now,
        };
    }

    public Dictionary<string, string> ReadProps() =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(Props) ?? new();

    private static string? Clip(string? v, int max) =>
        string.IsNullOrWhiteSpace(v) ? null : (v.Length > max ? v[..max] : v);
}
