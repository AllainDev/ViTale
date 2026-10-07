namespace Domain.Entities;

/// <summary>
/// V3-10: ảnh đính kèm điểm đến. Lưu R2 key + kích thước + alt đa ngôn ngữ + credit/license bắt buộc.
/// </summary>
public class CheckpointImage
{
    public Guid Id { get; private set; }
    public Guid CheckpointId { get; private set; }
    public string R2Key { get; private set; } = string.Empty;
    public string? ThumbR2Key { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public string? AltEn { get; private set; }
    public string? AltVi { get; private set; }
    public string Credit { get; private set; } = string.Empty;
    public string License { get; private set; } = string.Empty;
    public string? SourceUrl { get; private set; }
    public int SortOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected CheckpointImage() { }

    public void SetSortOrder(int sortOrder) => SortOrder = sortOrder;

    public static CheckpointImage Create(
        Guid checkpointId, string r2Key, int width, int height,
        string credit, string license, string? thumbR2Key = null,
        string? altEn = null, string? altVi = null, string? sourceUrl = null,
        int sortOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(r2Key)) throw new ArgumentException("r2Key required", nameof(r2Key));
        if (string.IsNullOrWhiteSpace(credit)) throw new ArgumentException("credit required", nameof(credit));
        if (string.IsNullOrWhiteSpace(license)) throw new ArgumentException("license required", nameof(license));
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "width/height must be positive");
        return new CheckpointImage
        {
            Id = Guid.CreateVersion7(),
            CheckpointId = checkpointId,
            R2Key = r2Key,
            ThumbR2Key = thumbR2Key,
            Width = width,
            Height = height,
            Credit = credit.Trim(),
            License = license.Trim(),
            AltEn = altEn?.Trim(),
            AltVi = altVi?.Trim(),
            SourceUrl = sourceUrl?.Trim(),
            SortOrder = sortOrder,
            CreatedAt = DateTime.UtcNow,
        };
    }
}
