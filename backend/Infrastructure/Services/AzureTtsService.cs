using System.Security;
using System.Text;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Azure AI Speech (REST, không cần SDK). Cần AZURE_SPEECH_KEY + AZURE_SPEECH_REGION (vd "southeastasia").
/// Giọng mặc định <c>vi-VN-HoaiMyNeural</c>; câu tiếng Anh dùng AZURE_TTS_VOICE_EN. Audio trả thẳng về client, không lưu.
/// </summary>
public class AzureTtsService : ITextToSpeechService
{
    private readonly HttpClient _http;
    private readonly ILogger<AzureTtsService> _logger;
    private readonly string _voiceVi = Environment.GetEnvironmentVariable("AZURE_TTS_VOICE") ?? "vi-VN-HoaiMyNeural";
    private readonly string _voiceEn = Environment.GetEnvironmentVariable("AZURE_TTS_VOICE_EN") ?? "en-US-AvaNeural";

    public AzureTtsService(IHttpClientFactory factory, ILogger<AzureTtsService> logger)
    {
        _http = factory.CreateClient("AzureTts");
        _logger = logger;
    }

    public async Task<byte[]> SynthesizeAsync(string text, string? language = null, CancellationToken ct = default)
    {
        var key = Environment.GetEnvironmentVariable("AZURE_SPEECH_KEY")?.Trim();
        var region = Environment.GetEnvironmentVariable("AZURE_SPEECH_REGION")?.Trim();
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(region))
            throw new AiServiceException("AZURE_SPEECH_KEY / AZURE_SPEECH_REGION not configured — TTS unavailable");

        var (lang, voice) = language == "en" ? ("en-US", _voiceEn) : ("vi-VN", _voiceVi);
        var ssml = $"<speak version='1.0' xml:lang='{lang}'><voice name='{voice}'>{SecurityElement.Escape(text)}</voice></speak>";

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1")
        {
            Content = new StringContent(ssml, Encoding.UTF8, "application/ssml+xml"),
        };
        request.Headers.Add("Ocp-Apim-Subscription-Key", key);
        request.Headers.Add("X-Microsoft-OutputFormat", "audio-24khz-48kbitrate-mono-mp3");
        request.Headers.Add("User-Agent", "ViTale");

        using var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Azure TTS failed: http={Http} reason={Reason}",
                (int)response.StatusCode, response.ReasonPhrase);
            throw new AiServiceException("Text-to-speech failed");
        }

        return await response.Content.ReadAsByteArrayAsync(ct);
    }
}
