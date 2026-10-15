namespace Application.Interfaces.Services;

public interface IEmailService
{
    Task<bool> SendEmailVerificationAsync(string toEmail, string verificationToken, string language = "en", CancellationToken ct = default);
    Task<bool> SendPasswordResetAsync(string toEmail, string resetToken, string language = "en", CancellationToken ct = default);
    Task<bool> SendWelcomeEmailAsync(string toEmail, string language = "en", CancellationToken ct = default);

    /// <summary>V13: xác nhận đã nhận phiếu cho khách (theo ngôn ngữ <paramref name="language"/> en|vi).</summary>
    Task<bool> SendRequestReceivedAsync(string toEmail, string code, string language, string type, string contactChannel, CancellationToken ct = default);

    /// <summary>V13: báo phiếu mới cho hộp thư ViTale (REQUESTS_NOTIFY_EMAIL).</summary>
    Task<bool> SendStaffRequestNotificationAsync(string code, string type, string name, string email, string messagePreview, CancellationToken ct = default);

    /// <summary>V3-21: mục sức khoẻ hệ thống chuyển đỏ (tối đa 1 mail / 30 phút / mục).</summary>
    Task<bool> SendHealthAlertAsync(IReadOnlyList<string> lines, CancellationToken ct = default);

    /// <summary>V4-17: biên nhận thanh toán Premium cho khách (en|vi theo ngôn ngữ của đơn). <paramref name="amount"/>, <paramref name="gateway"/> đã định dạng sẵn.</summary>
    Task<bool> SendPaymentReceiptAsync(string toEmail, string language, string code, string amount, string gateway,
        DateTime paidAtUtc, DateTime premiumUntilUtc, CancellationToken ct = default);

    /// <summary>V4-17: báo Manager (PAYMENT_NOTIFY_EMAIL ⇒ REQUESTS_NOTIFY_EMAIL). <paramref name="adminPath"/> bắt đầu bằng "/admin/payments".</summary>
    Task<bool> SendPaymentManagerNotifyAsync(string title, IReadOnlyList<string> lines, string adminPath, CancellationToken ct = default);
}
