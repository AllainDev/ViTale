namespace Domain.Common;

public static class Constants
{
    public const string TidClaimType = "tid";

    // ── Auth token lifetimes ───────────────────────────────────────────────
    /// <summary>Access token (JWT) sống ngắn — luôn được enforce bởi ValidateLifetime.</summary>
    public const int AccessTokenLifetimeMinutes = 15;

    /// <summary>Refresh token sống 30 ngày, lưu hash trong DB, xoay vòng mỗi lần dùng.</summary>
    public const int RefreshTokenLifetimeDays = 30;
}
