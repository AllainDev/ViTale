using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services;

/// <summary>
/// Nguồn DUY NHẤT của secret ký HMAC cho QR token búp bê (TASK-22).
/// Thứ tự ưu tiên: biến môi trường TRƯỚC, cấu hình SAU — appsettings*.json bị
/// commit vào repo công khai nên KHÔNG BAO GIỜ được là nơi chứa secret.
/// Fail-closed: thiếu / quá ngắn / còn placeholder ⇒ ném lỗi (Program.cs gọi lúc khởi động).
/// </summary>
public static class DollTokenSecret
{
    public const string EnvVar = "DOLL_TOKEN_HMAC_SECRET";
    public const int MinLength = 32;

    public static string Resolve(IConfiguration configuration) =>
        Resolve(configuration, Environment.GetEnvironmentVariable);

    /// <param name="getEnv">Tách ra để test không phải sửa biến môi trường của cả tiến trình.</param>
    public static string Resolve(IConfiguration configuration, Func<string, string?> getEnv)
    {
        var secret = NullIfBlank(getEnv(EnvVar))
                     ?? NullIfBlank(configuration[EnvVar])
                     ?? NullIfBlank(configuration["DollToken:HmacSecret"])
                     ?? throw new InvalidOperationException(
                         $"{EnvVar} is not configured. Set the environment variable (or put it in .env for local dev).");

        if (secret.Length < MinLength)
            throw new InvalidOperationException(
                $"{EnvVar} must be at least {MinLength} characters. Current length: {secret.Length}.");

        // Chặn các giá trị placeholder từng nằm trong repo công khai (.env.example, appsettings.json cũ).
        if (secret.StartsWith("CHANGE-ME", StringComparison.OrdinalIgnoreCase) ||
            secret.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"{EnvVar} is still set to the placeholder value. Generate a real secret before starting the application.");

        return secret;
    }

    private static string? NullIfBlank(string? v) => string.IsNullOrWhiteSpace(v) ? null : v;
}
