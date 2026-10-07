using Application.DTOs.Quota;

namespace Application.Interfaces.Services;

/// <summary>
/// F-046: Vietnamese word segmenter. Fix cứng cho stuck-word issue của MiniMax BPE.
///
/// Model LLM (M2/M3 series) đôi khi drop leading-space token giữa các từ tiếng Việt,
/// sinh ra output kiểu "thànhphố", "Mộtthanh gươm", "trung tâmHà Nội"…
/// Dictionary-based normalizer chỉ fix được các từ phổ biến trong whitelist, không robust.
///
/// Segmenter dùng underthesea.word_tokenize() (ML model của VinAI) để tách từ dựa trên
/// corpus tiếng Việt ~20K unique tokens. Sau đó reconstruct với punctuation spacing.
/// Graceful degradation: nếu service chết, return input unchanged.
/// </summary>
public interface IChatTextSegmenter
{
    /// <summary>
    /// Segment full text thành dạng có dấu cách đúng.
    /// Implementation: gọi HTTP POST /segment đến vitale_segmenter service.
    /// </summary>
    /// <param name="text">Raw text từ LLM (có thể chứa stuck words).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Segmented text. Nếu service lỗi, trả về <paramref name="text"/> không đổi.</returns>
    Task<string> SegmentAsync(string text, CancellationToken ct);
}
