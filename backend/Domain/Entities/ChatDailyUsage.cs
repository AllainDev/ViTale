namespace Domain.Entities;

/// <summary>
/// V3-08 (E3): số câu hỏi + token chat của một tài khoản trong một ngày (giờ VN).
/// Hàng <see cref="GlobalTravelerId"/> = tổng toàn hệ thống (ngân sách token chung).
/// Ghi bằng SQL nguyên tử ở repository — entity chỉ để EF tạo bảng/đọc.
/// </summary>
public class ChatDailyUsage
{
    /// <summary>Hàng tổng toàn hệ thống trong ngày.</summary>
    public static readonly Guid GlobalTravelerId = Guid.Empty;

    public Guid TravelerId { get; private set; }
    public DateOnly Day { get; private set; }
    public int Questions { get; private set; }
    public int Tokens { get; private set; }
    /// <summary>V4-07: số ký tự đã đọc bằng giọng (sau SpeechText.ForSpeech).</summary>
    public int TtsChars { get; private set; }

    protected ChatDailyUsage() { }
}
