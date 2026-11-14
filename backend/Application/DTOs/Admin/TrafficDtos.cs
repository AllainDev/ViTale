namespace Application.DTOs.Admin;

/// <summary>Traffic dashboard: tham số GET /admin/traffic. Range: 24h | 7d | 30d; From/To (ngày VN) thắng Range.</summary>
public sealed record TrafficQuery(string? Range, DateOnly? From, DateOnly? To, string? Device, string? Country, string? Path);

/// <summary>At = đầu bucket, giờ VN, Kind Unspecified. Values có đủ mọi khoá trong <see cref="TrafficSeries.Keys"/>.</summary>
public sealed record TrafficPoint(DateTime At, IReadOnlyDictionary<string, int> Values);

public sealed record TrafficSeries(IReadOnlyList<string> Keys, IReadOnlyList<TrafficPoint> Points);

public sealed record TrafficTotals(int Visitors, int PageViews, int ChatQuestions, int Chatters, int NewAccounts);

public sealed record TrafficKeyCount(string Key, int Count);

public sealed record TrafficTokenDay(DateOnly Date, long Tokens);

/// <summary>Bucket: "hour" | "day"; From/To giờ VN, To loại trừ. Previous = khoảng cùng độ dài ngay trước.
/// Rankings khoá: pages, countries, screens, browsers, os — top 10 trên cả khoảng.</summary>
public sealed record TrafficResponse(
    DateTime From, DateTime To, string Bucket,
    TrafficTotals Totals, TrafficTotals Previous,
    TrafficSeries Visitors, TrafficSeries PageViews, TrafficSeries Pages, TrafficSeries NewVsReturning,
    TrafficSeries Devices, TrafficSeries Os, TrafficSeries Browsers, TrafficSeries Countries,
    TrafficSeries ChatByTier, TrafficSeries Chatters, TrafficSeries LimitHits, TrafficSeries NewAccounts,
    IReadOnlyList<TrafficTokenDay> TokensByDay, long DailyTokenBudget,
    IReadOnlyDictionary<string, IReadOnlyList<TrafficKeyCount>> Rankings);
