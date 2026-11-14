using Domain.Common;

namespace Domain.Entities;

/// <summary>
/// Curated Hà Nội knowledge base entries used for RAG-lite retrieval
/// (Postgres full-text search) so the AI guide has grounded facts instead
/// of relying on the LLM's general knowledge.
/// </summary>
public class HanoiKnowledge
{
    public Guid Id { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string Topic { get; private set; } = string.Empty;
    public string Question { get; private set; } = string.Empty;
    public string Answer { get; private set; } = string.Empty;
    public string? Keywords { get; private set; }
    public string Language { get; private set; } = string.Empty;
    public string? Source { get; private set; }
    public bool IsActive { get; private set; }
    /// <summary>Tên gọi khác của quán (phẩy ngăn cách) — PlaceLinks nhận ra khi câu trả lời gọi tắt.</summary>
    public string? Aliases { get; private set; }
    /// <summary>Toạ độ quán (category food) — gợi ý quán gần vị trí khách.</summary>
    public double? Latitude { get; private set; }
    public double? Longitude { get; private set; }
    /// <summary>Giờ mở cửa dạng "Mo-Su 06:00-10:00; Mo off" (xem Application.Services.OpeningHours).</summary>
    public string? OpeningHours { get; private set; }
    /// <summary>Nhãn món quán bán, phân cách "; " (Application.Services.DishCatalog) — có thì chọn quán theo món dựa vào đây thay vì chữ trong bài.</summary>
    public string? Dishes { get; private set; }
    /// <summary>Ngày diễn ra (category event, giờ Việt Nam). Qua <see cref="EndsOn"/> thì tìm kiếm bỏ qua bài.</summary>
    public DateOnly? StartsOn { get; private set; }
    public DateOnly? EndsOn { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected HanoiKnowledge() { }

    public static HanoiKnowledge Create(
        string category, string topic, string question, string answer,
        string language, string? keywords = null, string? source = null)
    {
        if (language != "vi" && language != "en")
            throw new ArgumentException("Language must be 'vi' or 'en'", nameof(language));
        if (string.IsNullOrWhiteSpace(question))
            throw new ArgumentException("Question required", nameof(question));
        if (string.IsNullOrWhiteSpace(answer))
            throw new ArgumentException("Answer required", nameof(answer));

        return new HanoiKnowledge
        {
            Id = Guid.CreateVersion7(),
            Category = category.Trim().ToLowerInvariant(),
            Topic = topic.Trim(),
            Question = question.Trim(),
            Answer = answer.Trim(),
            Keywords = keywords?.Trim(),
            Language = language,
            Source = source?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Deactivate() => IsActive = false;

    public void SetSchedule(DateOnly startsOn, DateOnly endsOn)
    {
        if (endsOn < startsOn)
            throw new ArgumentException("EndsOn must not be before StartsOn", nameof(endsOn));
        StartsOn = startsOn;
        EndsOn = endsOn;
    }
}
