namespace Application.DTOs.Admin;

/// <summary>V17: thống kê kinh doanh cho Manager (01-CONTRACTS C.3).</summary>
public sealed record OverviewResponse(
    DateOnly From, DateOnly To,
    OverviewTokens Tokens,
    OverviewRequests Requests,
    OverviewCheckins Checkins,
    OverviewNewUsers NewUsers,
    IReadOnlyList<DayCount> ClaimsByDay,
    IReadOnlyList<DollClaim> ClaimsByDoll,
    IReadOnlyList<StatusCount> RequestStatusCounts,
    IReadOnlyList<CheckpointCount> TopCheckpoints,
    IReadOnlyList<DayCount> NewUsersByDay,
    // V4-20: doanh thu Premium THÁNG HIỆN TẠI (giờ VN, không theo khoảng from/to) — chỉ đơn `paid`, USD và VND tách riêng.
    long PaymentsMonthUsdCents = 0,
    long PaymentsMonthVnd = 0);

public sealed record OverviewTokens(int Generated, int Claimed, double ClaimRate);

public sealed record OverviewRequests(IReadOnlyList<TypeCount> ByType, IReadOnlyList<StatusCount> ByStatus, double? MedianFirstResponseHours);

public sealed record OverviewCheckins(int Total, IReadOnlyList<DayCount> ByDay);

public sealed record OverviewNewUsers(int Total, IReadOnlyList<DayCount> ByDay);

public sealed record DayCount(DateOnly Date, int Count);

public sealed record DollClaim(Guid ProductId, string Name, int Count);

public sealed record TypeCount(string Type, int Count);

public sealed record StatusCount(string Status, int Count);

public sealed record CheckpointCount(Guid Id, string Name, int Count);