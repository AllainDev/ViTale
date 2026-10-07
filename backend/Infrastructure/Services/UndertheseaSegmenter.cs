using System.Net.Http.Json;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// HTTP client cho vitale_segmenter (FastAPI + underthesea).
/// Endpoint: POST /segment body {"text": "..."} → {"text": "...", "duration_ms": 12, "cached": false}
/// Timeout 3s. On error: return input unchanged (graceful degradation — chat vẫn hoạt động
/// kể cả khi segmenter down, chỉ là response có thể còn stuck words).
/// </summary>
public class UndertheseaSegmenter : IChatTextSegmenter
{
    private readonly HttpClient _http;
    private readonly ILogger<UndertheseaSegmenter> _logger;

    public UndertheseaSegmenter(IHttpClientFactory factory, ILogger<UndertheseaSegmenter> logger)
    {
        _http = factory.CreateClient("Segmenter");
        if (_http.BaseAddress == null)
        {
            // Default: gọi qua Docker network. Có thể override bằng env SEGMENTER_URL.
            var baseUrl = Environment.GetEnvironmentVariable("SEGMENTER_URL")
                ?? "http://vitale_segmenter:5001";
            _http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        }
        _http.Timeout = TimeSpan.FromSeconds(3);
        _logger = logger;
        _logger.LogInformation("UndertheseaSegmenter ready: baseAddress={Base}", _http.BaseAddress);
    }

    public async Task<string> SegmentAsync(string text, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(text)) return text ?? string.Empty;

        try
        {
            var response = await _http.PostAsJsonAsync("segment", new { text }, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Segmenter returned {Status} for text length {Len}",
                    (int)response.StatusCode, text.Length);
                return text;  // Graceful fallback
            }
            var result = await response.Content.ReadFromJsonAsync<SegmentResponse>(ct);
            return result?.Text ?? text;
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("Segmenter timeout (3s) for text length {Len}", text.Length);
            return text;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Segmenter call failed for text length {Len}", text.Length);
            return text;
        }
    }

    private record SegmentResponse(string Text, int DurationMs, bool Cached);
}
