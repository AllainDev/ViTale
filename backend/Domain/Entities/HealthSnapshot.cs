namespace Domain.Entities;

/// <summary>
/// V3-21: một lần đo sức khoẻ hệ thống (job gọi mỗi 10 phút từ GitHub Actions). <see cref="Items"/> là JSON mảng
/// <c>HealthItem</c> — trang admin chỉ đọc bảng này, không gọi ra ngoài. Giữ 7 ngày.
/// </summary>
public class HealthSnapshot
{
    public Guid Id { get; private set; }
    public DateTime CreatedAt { get; private set; }
    /// <summary>ok | warn | crit — mức xấu nhất trong các mục.</summary>
    public string Overall { get; private set; } = "ok";
    public string Items { get; private set; } = "[]";

    private HealthSnapshot() { }

    public static HealthSnapshot Create(string overall, string itemsJson, DateTime now) =>
        new() { Id = Guid.CreateVersion7(), CreatedAt = now, Overall = overall, Items = itemsJson };
}

/// <summary>V3-21: nhật ký job nền (snapshot sức khoẻ, dọn dẹp) — để biết job có chạy / có lỗi. Giữ 30 ngày.</summary>
public class JobRun
{
    public Guid Id { get; private set; }
    public string Job { get; private set; } = string.Empty;
    public DateTime StartedAt { get; private set; }
    public DateTime FinishedAt { get; private set; }
    public bool Ok { get; private set; }
    public string? Detail { get; private set; }

    private JobRun() { }

    public static JobRun Create(string job, DateTime startedAt, DateTime finishedAt, bool ok, string? detail) => new()
    {
        Id = Guid.CreateVersion7(), Job = job, StartedAt = startedAt, FinishedAt = finishedAt, Ok = ok,
        Detail = detail is { Length: > 500 } ? detail[..500] : detail,
    };
}

/// <summary>
/// V3-21: bộ đếm theo ngày (UTC) cho số liệu không có bảng riêng: <c>email_sent</c>, <c>email_failed</c>, <c>rate_limited</c>.
/// Cloud Run tắt về 0 instance ⇒ không đếm trong RAM. Tăng bằng upsert nguyên tử (HealthCounterService).
/// </summary>
public class HealthCounter
{
    public DateOnly Day { get; private set; }
    public string Key { get; private set; } = string.Empty;
    public int Count { get; private set; }

    private HealthCounter() { }
}
