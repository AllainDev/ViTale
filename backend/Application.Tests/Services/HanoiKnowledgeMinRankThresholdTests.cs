using Infrastructure.Services;
using Xunit;

namespace Application.Tests.Services;

/// <summary>
/// V-23c fix (Option A): sanity test cho MinRankThreshold constant trong
/// <see cref="HanoiKnowledgeService"/>. Threshold quá cao sẽ drop valid chunks;
/// threshold = 0 sẽ không filter gì cả. Khi threshold thay đổi trong source,
/// assert này sẽ catch regression khiến chatbot trở lại mode hallucinate-from-low-rank.
/// </summary>
public class HanoiKnowledgeMinRankThresholdTests
{
    [Fact]
    public void MinRankThreshold_PositiveAndReasonable()
    {
        // Threshold phải > 0 (nếu = 0 thì filter không loại được gì — về cơ bản tắt V-23c fix).
        Assert.True(HanoiKnowledgeService.MinRankThreshold > 0.0,
            $"MinRankThreshold must be > 0 to filter low-rank chunks (got {HanoiKnowledgeService.MinRankThreshold}).");

        // Threshold ≤ 0.5: với ts_rank thường max ~1.0, threshold 0.5 cho phép chunk
        // match 'pho' xuất hiện 2-3 lần trong answer đi qua (vì rank ~0.1-0.3).
        // Nếu threshold > 0.5 có khả năng cao drop các chunk vẫn relevant.
        Assert.True(HanoiKnowledgeService.MinRankThreshold <= 0.5,
            $"MinRankThreshold must be ≤ 0.5 (got {HanoiKnowledgeService.MinRankThreshold}); cao hơn có thể drop valid chunks.");

        // Threshold nên có 2 chữ số thập phân (0.05, 0.1, 0.2): docs quy ước, dễ điều chỉnh.
        // Nếu constant = 0.1234567 thì có thể là do refactor vô tình — assert các giá trị hợp lý.
        var allowedValues = new[] { 0.01, 0.02, 0.03, 0.05, 0.10, 0.15, 0.20 };
        Assert.Contains(HanoiKnowledgeService.MinRankThreshold, allowedValues);
    }
}
