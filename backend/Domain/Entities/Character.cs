using System.Text.Json;

namespace Domain.Entities;

public class Character
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Region { get; private set; } = string.Empty;
    public string ModelUrl { get; private set; } = string.Empty;
    public string AnimationClips { get; private set; } = "{}";
    public string? Description { get; private set; }
    public bool IsDeleted { get; private set; }
    public string? ModelKey { get; private set; }
    public long? ModelSizeBytes { get; private set; }
    public DateTime? ModelUploadedAt { get; private set; }
    public double ModelScale { get; private set; } = 2.0;
    public double ModelPositionY { get; private set; } = -1.2;
    public DateTime UpdatedAt { get; private set; }
    public bool HasFile => !string.IsNullOrWhiteSpace(ModelUrl);

    public const int MaxNameLength = 100;

    /// <summary>FK to the canonical Region entity. Nullable for backward compatibility.</summary>
    public Guid? RegionId { get; private set; }

    // ── Navigation properties ────────────────────────────────────────────────
    public virtual ICollection<Checkpoint> Checkpoints { get; private set; } = new List<Checkpoint>();
    public virtual Region? RegionEntity { get; private set; }

    /// <summary>Các Product đang dùng Character này làm model (P03a — D10). Unique filter ở DB.</summary>
    public virtual ICollection<Product> ProductsAsModel { get; private set; } = new List<Product>();

    /// <summary>V-XXX fix-admin-baseline: FK inverse của Product.ModelId. Cho phép
    /// query `Character.Query().Where(c => c.ProductId == p.Id)` ở AdminController.GetDolls.
    /// Hiện tại 1 Character là model cho 1 Doll (1:1 với P03a); để nullable để giữ
    /// backward compat với các character "global" không gắn Doll.</summary>
    public Guid? ProductId { get; private set; }

    protected Character() { }

    public static Character Create(string name, string region, string modelUrl, string animationClips, string? description = null, Guid? regionId = null)
    {
        return new Character
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            Region = region,
            RegionId = regionId,
            ModelUrl = modelUrl,
            AnimationClips = animationClips,
            Description = description,
            IsDeleted = false,
            UpdatedAt = DateTime.UtcNow
        };
    }

    /// <summary>V07: tạo model chưa có file (Manager upload file sau — V08).</summary>
    public static Character CreateEmpty(string name, string? description, Guid? regionId, string regionName)
    {
        return new Character
        {
            Id = Guid.CreateVersion7(),
            Name = RequireName(name),
            Region = regionName ?? string.Empty,
            RegionId = regionId,
            ModelUrl = string.Empty,
            AnimationClips = "{}",
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            IsDeleted = false,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void UpdateDetails(string name, string? description, Guid? regionId, string regionName, double modelScale, double modelPositionY)
    {
        if (modelScale < 0.1 || modelScale > 10)
            throw new ArgumentException("modelScale must be within [0.1, 10].", nameof(modelScale));
        if (modelPositionY < -5 || modelPositionY > 5)
            throw new ArgumentException("modelPositionY must be within [-5, 5].", nameof(modelPositionY));

        Name = RequireName(name);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        RegionId = regionId;
        Region = regionName ?? string.Empty;
        ModelScale = modelScale;
        ModelPositionY = modelPositionY;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AttachFile(string url, string key, long sizeBytes, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(url)) throw new ArgumentException("url is required.", nameof(url));
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("key is required.", nameof(key));
        if (sizeBytes <= 0) throw new ArgumentException("sizeBytes must be > 0.", nameof(sizeBytes));

        ModelUrl = url;
        ModelKey = key;
        ModelSizeBytes = sizeBytes;
        ModelUploadedAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    private static string RequireName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength) throw new ArgumentException($"Name must be at most {MaxNameLength} characters.", nameof(name));
        return trimmed;
    }

    public void Update(string name, string region, string modelUrl, string? description, Guid? regionId = null)
    {
        Name = name;
        Region = region;
        ModelUrl = modelUrl;
        Description = description;
        if (regionId.HasValue) RegionId = regionId.Value;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SoftDelete()
    {
        IsDeleted = true;
        UpdatedAt = DateTime.UtcNow;
    }
}

