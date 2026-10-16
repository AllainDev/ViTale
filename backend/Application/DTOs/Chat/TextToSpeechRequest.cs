namespace Application.DTOs;

/// <param name="Language">"vi" | "en" — ngôn ngữ câu trả lời; null ⇒ để nhà cung cấp tự đoán.</param>
public record TextToSpeechRequest(string? Text, string? Language = null);
