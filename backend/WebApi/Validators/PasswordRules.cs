using FluentValidation;

namespace WebApi.Validators;

/// <summary>
/// Chính sách mật khẩu dùng chung cho đăng ký, đặt lại và đổi mật khẩu.
/// Theo NIST SP 800-63B: ưu tiên độ dài, CHO PHÉP dấu cách (passphrase),
/// không ép đổi mật khẩu định kỳ. Khớp contract trong ViTale.Auth.http.
/// Thông báo giữ tiếng Anh — frontend dịch qua translateAuthError (Canvas.tsx).
/// </summary>
public static class PasswordRules
{
    public const int MinLength = 10;

    /// <summary>
    /// Trần độ dài chống DoS (băm Argon2id tốn tài nguyên), vẫn thoả yêu cầu
    /// "chấp nhận ≥ 64 ký tự" của NIST. Argon2id KHÔNG cắt ở 72 byte như BCrypt (F-034).
    /// </summary>
    public const int MaxLength = 128;

    private const string SpecialChars = "!@#$%^&*()_+-=[]{}|;:',.<>?/`~\\\"";

    public static IRuleBuilderOptions<T, string> ApplyPasswordPolicy<T>(
        this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty().WithMessage("Password is required")
            .MinimumLength(MinLength)
                .WithMessage($"Password must be at least {MinLength} characters")
            .MaximumLength(MaxLength)
                .WithMessage($"Password must not exceed {MaxLength} characters")
            .Must(HasDigit)
                .WithMessage("Password must contain at least one number")
            .Must(HasUpper)
                .WithMessage("Password must contain at least one uppercase letter")
            .Must(HasLower)
                .WithMessage("Password must contain at least one lowercase letter")
            .Must(HasSpecial)
                .WithMessage("Password must contain at least one special character");

    private static bool HasDigit(string? p)   => p is not null && p.Any(char.IsDigit);
    private static bool HasUpper(string? p)   => p is not null && p.Any(char.IsUpper);
    private static bool HasLower(string? p)   => p is not null && p.Any(char.IsLower);
    private static bool HasSpecial(string? p) => p is not null && p.Any(SpecialChars.Contains);

    // KHÔNG có luật cấm dấu cách — NIST SP 800-63B §5.1.1.2 yêu cầu chấp nhận
    // mọi ký tự ASCII in được, kể cả dấu cách, để không chặn passphrase.
}
