namespace Domain.Constants;

public static class GamificationConstants
{
    public const int BaseCheckinXp = 50;
    public const int DollBonusXp = 100;

    /// <summary>Đệm tối đa cộng vào bán kính checkpoint theo độ chính xác GPS.</summary>
    public const double MaxAccuracyBufferMeters = 50;

    /// <summary>Accuracy kém hơn ⇒ từ chối, yêu cầu thiết bị lấy lại vị trí.</summary>
    public const double MaxAcceptableAccuracyMeters = 150;

    /// <summary>300 km/h — ngưỡng chống di chuyển bất khả thi (giả lập GPS).</summary>
    public const double MaxPlausibleSpeedMps = 300_000.0 / 3600;

    /// <summary>Dưới 1 km không xét tốc độ (nhiễu GPS).</summary>
    public const double SpeedCheckMinDistanceMeters = 1_000;
}