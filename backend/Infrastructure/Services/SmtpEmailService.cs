using Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;

namespace Infrastructure.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailService> _logger;
    private readonly string _smtpHost;
    private readonly int _smtpPort;
    private readonly string _smtpUsername;
    private readonly string _smtpPassword;
    private readonly string _fromEmail;
    private readonly string _fromName;
    private readonly string _frontendUrl;
    private readonly bool _isConfigured;
    private readonly Health.IHealthCounter? _counter;

    /// <summary>V3-21: DI dùng hàm dựng này để đếm thư gửi / lỗi theo ngày (trang Sức khoẻ hệ thống).</summary>
    public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger, Health.IHealthCounter counter) : this(config, logger)
    {
        _counter = counter;
    }

    public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
    {
        _config = config;
        _logger = logger;

        _smtpHost = config["SMTP_HOST"] ?? Environment.GetEnvironmentVariable("SMTP_HOST") ?? "";
        // M-6: Use TryParse to prevent FormatException crash if SMTP_PORT is misconfigured.
        var portStr = config["SMTP_PORT"] ?? Environment.GetEnvironmentVariable("SMTP_PORT") ?? "587";
        _smtpPort = int.TryParse(portStr, out var parsedPort) ? parsedPort : 587;
        _smtpUsername = config["SMTP_USERNAME"] ?? Environment.GetEnvironmentVariable("SMTP_USERNAME") ?? "";
        _smtpPassword = config["SMTP_PASSWORD"] ?? Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? "";
        _fromEmail = config["SMTP_FROM_EMAIL"] ?? Environment.GetEnvironmentVariable("SMTP_FROM_EMAIL") ?? "noreply@vitale.com";
        _fromName = config["SMTP_FROM_NAME"] ?? Environment.GetEnvironmentVariable("SMTP_FROM_NAME") ?? "ViTale";
        _frontendUrl = config["FRONTEND_URL"] ?? Environment.GetEnvironmentVariable("FRONTEND_URL") ?? "http://localhost:3000";

        _isConfigured = !string.IsNullOrEmpty(_smtpHost) && !string.IsNullOrEmpty(_smtpUsername);

        if (!_isConfigured)
        {
            _logger.LogWarning("SMTP is not configured. Email sending will be simulated.");
        }
    }

    public async Task<bool> SendEmailVerificationAsync(string toEmail, string verificationToken, string language = "en", CancellationToken ct = default)
    {
        var vi = NormalizeLanguage(language);
        var escapedToken = Uri.EscapeDataString(verificationToken);
        var verificationUrl = $"{_frontendUrl}/auth/verify-email?token={escapedToken}";
        var subject = vi ? "Xác minh email ViTale của bạn" : "Verify your ViTale email";

        var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "Emails", vi ? "Verification.vi.html" : "Verification.en.html");
        var body = await File.ReadAllTextAsync(templatePath, ct);
        // V4-13: không ghép tên người nhập vào thư (chống dùng ViTale gửi thư rác tới email người khác).
        body = body.Replace("{{VerificationUrl}}", verificationUrl);

        return await SendEmailAsync(toEmail, subject, body, ct);
    }

    public async Task<bool> SendPasswordResetAsync(string toEmail, string resetToken, string language = "en", CancellationToken ct = default)
    {
        var vi = NormalizeLanguage(language);
        var escapedToken = Uri.EscapeDataString(resetToken);
        var resetUrl = $"{_frontendUrl}/auth/reset-password?token={escapedToken}";
        var subject = vi ? "Đặt lại mật khẩu ViTale" : "Reset your ViTale password";

        var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "Emails", vi ? "PasswordReset.vi.html" : "PasswordReset.en.html");
        var body = await File.ReadAllTextAsync(templatePath, ct);
        body = body.Replace("{{ResetUrl}}", resetUrl);

        return await SendEmailAsync(toEmail, subject, body, ct);
    }

    public async Task<bool> SendWelcomeEmailAsync(string toEmail, string language = "en", CancellationToken ct = default)
    {
        var vi = NormalizeLanguage(language);
        var subject = vi ? "Chào mừng bạn đến với ViTale" : "Welcome to ViTale";

        var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "Emails", vi ? "Welcome.vi.html" : "Welcome.en.html");
        var body = await File.ReadAllTextAsync(templatePath, ct);
        body = body.Replace("{{FrontendUrl}}", _frontendUrl);

        return await SendEmailAsync(toEmail, subject, body, ct);
    }

    private static bool NormalizeLanguage(string? lang) =>
        string.Equals(lang, "vi", StringComparison.OrdinalIgnoreCase);

    // ── V13: phiếu yêu cầu ─────────────────────────────────────────────
    private static readonly Dictionary<string, (string En, string Vi)> RequestTypeNames = new()
    {
        ["Order"] = ("Order a doll", "Đặt mua búp bê"), // FINDINGS V4-011: cùng chữ với form Liên hệ
        ["ProductQuestion"] = ("Ask about a doll", "Hỏi về sản phẩm"),
        ["AccountSupport"] = ("Account help", "Hỗ trợ tài khoản"), // FINDINGS V4-011: cùng chữ với form Liên hệ
        ["Other"] = ("Other", "Khác"),
    };

    private static readonly Dictionary<string, (string En, string Vi)> ChannelNames = new()
    {
        ["email"] = ("email", "email"),
        ["phone"] = ("phone", "điện thoại"),
        ["whatsapp"] = ("WhatsApp", "WhatsApp"),
        ["zalo"] = ("Zalo", "Zalo"),
    };

    private static string Enc(string? value) => System.Net.WebUtility.HtmlEncode(value ?? string.Empty);

    public async Task<bool> SendRequestReceivedAsync(string toEmail, string code, string language, string type, string contactChannel, CancellationToken ct = default)
    {
        var vi = language == "vi";
        var subject = vi ? $"ViTale đã nhận yêu cầu {code}" : $"We've received your request {code}";
        var typeName = RequestTypeNames.TryGetValue(type, out var tn) ? (vi ? tn.Vi : tn.En) : type;
        var channel = ChannelNames.TryGetValue(contactChannel, out var cn) ? (vi ? cn.Vi : cn.En) : contactChannel;

        var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "Emails", vi ? "RequestReceived.vi.html" : "RequestReceived.en.html");
        var body = await File.ReadAllTextAsync(templatePath, ct);
        // Mọi giá trị khách nhập đều HtmlEncode trước khi ghép vào template (chống chèn HTML vào email).
        // V4-13: không có tên khách trong thư gửi khách.
        body = body.Replace("{{Code}}", Enc(code))
                   .Replace("{{Type}}", Enc(typeName))
                   .Replace("{{Channel}}", Enc(channel));

        return await SendEmailAsync(toEmail, subject, body, ct);
    }

    public async Task<bool> SendStaffRequestNotificationAsync(string code, string type, string name, string email, string messagePreview, CancellationToken ct = default)
    {
        var to = _config["REQUESTS_NOTIFY_EMAIL"] ?? Environment.GetEnvironmentVariable("REQUESTS_NOTIFY_EMAIL") ?? "vitale.vietnam@gmail.com";
        var typeName = RequestTypeNames.TryGetValue(type, out var tn) ? tn.Vi : type;
        var subject = $"[ViTale] Phiếu mới {code} ({typeName})";
        var adminUrl = (_config["FrontendUrl"] ?? _frontendUrl).TrimEnd('/');

        var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "Emails", "RequestStaffNotify.html");
        var body = await File.ReadAllTextAsync(templatePath, ct);
        body = body.Replace("{{Code}}", Enc(code))
                   .Replace("{{CodeUrl}}", Uri.EscapeDataString(code))
                   .Replace("{{Type}}", Enc(typeName))
                   .Replace("{{Name}}", Enc(name))
                   .Replace("{{Email}}", Enc(email))
                   .Replace("{{Preview}}", Enc(messagePreview))
                   .Replace("{{AdminUrl}}", Enc(adminUrl));

        return await SendEmailAsync(to, subject, body, ct);
    }

    /// <summary>V3-21: báo mục sức khoẻ chuyển đỏ — gửi HEALTH_ALERT_EMAIL (mặc định = REQUESTS_NOTIFY_EMAIL).</summary>
    public async Task<bool> SendHealthAlertAsync(IReadOnlyList<string> lines, CancellationToken ct = default)
    {
        var to = _config["HEALTH_ALERT_EMAIL"] ?? Environment.GetEnvironmentVariable("HEALTH_ALERT_EMAIL")
            ?? _config["REQUESTS_NOTIFY_EMAIL"] ?? Environment.GetEnvironmentVariable("REQUESTS_NOTIFY_EMAIL") ?? "vitale.vietnam@gmail.com";
        var list = string.Join("", lines.Select(l => $"<li>{Enc(l)}</li>"));
        var url = Enc(_frontendUrl.TrimEnd('/') + "/admin/system/health");
        var body = $"<p>Hệ thống ViTale có mục chuyển <b>đỏ</b>:</p><ul>{list}</ul><p><a href=\"{url}\">Mở trang Sức khoẻ hệ thống</a></p>";
        return await SendEmailAsync(to, $"[ViTale] Cảnh báo sức khoẻ hệ thống ({lines.Count})", body, ct);
    }

    // ── V4-17: thanh toán Premium ──────────────────────────────────────
    internal static string VnTime(DateTime utc) =>
        utc.AddHours(7).ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " (GMT+7)";

    public async Task<bool> SendPaymentReceiptAsync(string toEmail, string language, string code, string amount, string gateway,
        DateTime paidAtUtc, DateTime premiumUntilUtc, CancellationToken ct = default)
    {
        var vi = language == "vi";
        var subject = vi ? $"ViTale Premium — Đã nhận thanh toán ({code})" : $"ViTale Premium — Payment received ({code})";
        var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "Emails", vi ? "PaymentReceipt.vi.html" : "PaymentReceipt.en.html");
        var body = await File.ReadAllTextAsync(templatePath, ct);
        body = body.Replace("{{Code}}", Enc(code))
                   .Replace("{{Amount}}", Enc(amount))
                   .Replace("{{Gateway}}", Enc(gateway))
                   .Replace("{{PaidAt}}", Enc(VnTime(paidAtUtc)))
                   .Replace("{{PremiumUntil}}", Enc(VnTime(premiumUntilUtc)))
                   .Replace("{{FrontendUrl}}", Enc((_config["FrontendUrl"] ?? _frontendUrl).TrimEnd('/')));
        return await SendEmailAsync(toEmail, subject, body, ct);
    }

    public async Task<bool> SendPaymentManagerNotifyAsync(string title, IReadOnlyList<string> lines, string adminPath, CancellationToken ct = default)
    {
        var to = _config["PAYMENT_NOTIFY_EMAIL"] ?? Environment.GetEnvironmentVariable("PAYMENT_NOTIFY_EMAIL")
            ?? _config["REQUESTS_NOTIFY_EMAIL"] ?? Environment.GetEnvironmentVariable("REQUESTS_NOTIFY_EMAIL") ?? "vitale.vietnam@gmail.com";
        var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "Emails", "PaymentManagerNotify.html");
        var body = await File.ReadAllTextAsync(templatePath, ct);
        body = body.Replace("{{Title}}", Enc(title))
                   .Replace("{{Lines}}", string.Join("", lines.Select(l => $"<li>{Enc(l)}</li>")))
                   .Replace("{{AdminUrl}}", Enc((_config["FrontendUrl"] ?? _frontendUrl).TrimEnd('/') + adminPath));
        return await SendEmailAsync(to, $"[ViTale] {title}", body, ct);
    }

    /// <summary>Gửi thật qua SMTP (hoặc giả lập khi chưa cấu hình). virtual để test bắt nội dung đã dựng.</summary>
    protected virtual async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
    {
        if (!_isConfigured)
        {
            _logger.LogInformation("SIMULATED EMAIL: Subject={Subject}", subject); // V4-24 (L7): không log địa chỉ nhận
            _logger.LogDebug("Email body: {Body}", htmlBody);
            return true; // Simulate success
        }

        try
        {
            using var smtpClient = new SmtpClient(_smtpHost, _smtpPort)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_smtpUsername, _smtpPassword),
                Timeout = 30000 // 30 seconds
            };

            using var message = new MailMessage
            {
                From = new MailAddress(_fromEmail, _fromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };

            message.To.Add(toEmail);

            await smtpClient.SendMailAsync(message, ct);
            _logger.LogInformation("Email sent: {Subject}", subject);
            if (_counter is not null) await _counter.IncrementAsync("email_sent", CancellationToken.None);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email: {Subject}", subject);
            if (_counter is not null) await _counter.IncrementAsync("email_failed", CancellationToken.None);
            return false;
        }
    }
}
