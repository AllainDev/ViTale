using System.ComponentModel.DataAnnotations;

namespace Application.DTOs;

public record RegisterRequest(string Email, string Password, string FullName, string? Language = null)
{
    /// <summary>ngôn ngữ email/mặc định UI cho tài khoản mới: "en" hoặc "vi".</summary>
    [RegularExpression("^(en|vi)$", ErrorMessage = "Language must be 'en' or 'vi'.")]
    public string? Language { get; init; } = Language;
}