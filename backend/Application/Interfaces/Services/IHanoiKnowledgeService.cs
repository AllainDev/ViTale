using Application.DTOs;

namespace Application.Interfaces.Services;

/// <summary>
/// Retrieves relevant Hà Nội knowledge base chunks via Postgres full-text
/// search to inject into the chat LLM's system prompt (RAG-lite).
/// </summary>
public interface IHanoiKnowledgeService
{
    Task<IReadOnlyList<HanoiKnowledgeChunk>> SearchAsync(
        string query,
        string language,
        int topK = 3,
        string? category = null,
        CancellationToken ct = default);

    /// <summary>
    /// V-32.9f: Exact-keyword fetch for V-32.9 hot-zone accessory taps. Returns
    /// the canonical answer for an exact topic match, or `null` if no row matches
    /// the active language. Used by `/chat/accessory/{key}` to bypass LLM round-trip
    /// (~17s) for scripted accessory interactions — sub-second response from KB alone.
    /// </summary>
    Task<HanoiKnowledgeChunk?> GetByTopicAsync(
        string topic,
        string language,
        CancellationToken ct = default);

    /// <summary>Mọi quán ăn đang hoạt động có toạ độ — để chọn quán gần vị trí khách (NearbyPlaces).</summary>
    Task<IReadOnlyList<HanoiKnowledgeChunk>> GetPlacesAsync(
        string language,
        CancellationToken ct = default);

    /// <summary>Sự kiện (category event) có ngày diễn ra giao với [<paramref name="from"/>, <paramref name="to"/>],
    /// sắp theo ngày bắt đầu gần nhất rồi sự kiện ngắn ngày trước — để trả lời "dạo này Hà Nội có gì".</summary>
    Task<IReadOnlyList<HanoiKnowledgeChunk>> GetEventsAsync(
        string language,
        DateOnly from,
        DateOnly to,
        int max,
        CancellationToken ct = default);
}