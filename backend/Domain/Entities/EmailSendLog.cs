namespace Domain.Entities;

/// <summary>
/// V4-13: 1 dòng = 1 thư khách tự kích (đăng ký, gửi lại xác minh, xác nhận phiếu) đã được phép gửi.
/// Chỉ lưu SHA-256 của email (đã Trim + ToLowerInvariant), không lưu email rõ. Ghi bằng SQL ở EmailRecipientThrottle; dọn sau 2 ngày.
/// </summary>
public class EmailSendLog
{
    public long Id { get; private set; }
    public string RecipientHash { get; private set; } = string.Empty;
    public DateTime SentAt { get; private set; }

    protected EmailSendLog() { }
}
