namespace Application.Interfaces.Services;

public interface ITextToSpeechService
{
    /// <summary>
    /// Đọc <paramref name="text"/> (Việt, Anh hoặc trộn cả hai) thành MP3, không lưu file. Ném
    /// <see cref="Domain.Exceptions.AiServiceException"/> nếu chưa cấu hình hoặc nhà cung cấp lỗi.
    /// <paramref name="language"/> "vi" | "en" ⇒ đọc số, năm theo ngôn ngữ đó; null ⇒ tự đoán.
    /// </summary>
    Task<byte[]> SynthesizeAsync(string text, string? language = null, CancellationToken ct = default);
}
