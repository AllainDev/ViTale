using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// MiniMax T2A v2 (dùng chung MINIMAX_API_KEY với chat). Giọng mặc định
/// <c>Vietnamese_kindhearted_girl</c> + <c>language_boost=auto</c> đọc được cả câu trộn
/// Việt–Anh ("Hồ Gươm còn gọi là Sword Lake"). Audio trả thẳng về client, không lưu.
/// </summary>
public class MiniMaxTtsService : ITextToSpeechService
{
    private readonly HttpClient _http;
    private readonly ILogger<MiniMaxTtsService> _logger;
    private readonly string _model = Environment.GetEnvironmentVariable("MINIMAX_TTS_MODEL") ?? "speech-2.8-turbo";
    private readonly string _voice = Environment.GetEnvironmentVariable("MINIMAX_TTS_VOICE") ?? "Vietnamese_kindhearted_girl";

    public MiniMaxTtsService(IHttpClientFactory factory, ILogger<MiniMaxTtsService> logger)
    {
        _http = factory.CreateClient("MiniMaxTts");
        _logger = logger;
    }

    public async Task<byte[]> SynthesizeAsync(string text, string? language = null, CancellationToken ct = default)
    {
        var key = Environment.GetEnvironmentVariable("MINIMAX_API_KEY")?.Trim();
        if (string.IsNullOrEmpty(key))
            throw new AiServiceException("MINIMAX_API_KEY not configured — TTS unavailable");

        var baseUrl = (Environment.GetEnvironmentVariable("MINIMAX_BASE_URL") ?? "https://api.minimax.io/v1").TrimEnd('/');
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/t2a_v2")
        {
            Content = JsonContent.Create(new
            {
                model = _model,
                text,
                stream = false,
                // Câu tiếng Anh dùng "auto": chủ dự án nghe so sánh 31/10 thấy giọng Việt + "English" lơ lớ ("am nóng tấm").
                // Lỗi cũ "auto" đọc năm "1934" bằng tiếng Việt chỉ có ở speech-2.6; 2.8 đọc đúng (đã thử bằng Whisper).
                language_boost = language == "vi" ? "Vietnamese" : "auto",
                output_format = "hex",
                voice_setting = new { voice_id = _voice, speed = 1.0, vol = 1.0, pitch = 0 },
                audio_setting = new { sample_rate = 24000, bitrate = 64000, format = "mp3", channel = 1 },
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);

        using var response = await _http.SendAsync(request, ct);
        var body = response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<T2aResponse>(ct)
            : null;

        if (body?.BaseResp?.StatusCode != 0 || string.IsNullOrEmpty(body.Data?.Audio))
        {
            _logger.LogError("MiniMax TTS failed: http={Http} code={Code} msg={Msg}",
                (int)response.StatusCode, body?.BaseResp?.StatusCode, body?.BaseResp?.StatusMsg);
            throw new AiServiceException("Text-to-speech failed");
        }

        return Convert.FromHexString(body.Data.Audio);
    }

    private sealed record T2aResponse(
        [property: JsonPropertyName("data")] T2aData? Data,
        [property: JsonPropertyName("base_resp")] T2aBaseResp? BaseResp);

    private sealed record T2aData([property: JsonPropertyName("audio")] string? Audio);

    private sealed record T2aBaseResp(
        [property: JsonPropertyName("status_code")] int StatusCode,
        [property: JsonPropertyName("status_msg")] string? StatusMsg);
}
