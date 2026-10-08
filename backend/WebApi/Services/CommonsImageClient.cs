using System.Text.Json;

namespace WebApi.Services;

/// <summary>
/// V3-11: tải ảnh Wikimedia Commons theo trang mô tả (…/wiki/File:Tên.jpg) ở chiều rộng cho trước
/// (Commons tự resize). Dùng cho nhập nội dung điểm đến; ảnh nơi khác phải upload tay trong admin.
/// </summary>
public sealed class CommonsImageClient
{
    private readonly HttpClient _http;

    public CommonsImageClient(HttpClient http)
    {
        _http = http;
        // Chính sách Wikimedia: bắt buộc User-Agent có thông tin liên hệ.
        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("ViTale-content/1.0 (vitale.vietnam@gmail.com)");
        _http.Timeout = TimeSpan.FromSeconds(30);
    }

    public sealed record Image(byte[] Data, string ContentType, int Width, int Height);

    /// <summary>Tên file Commons từ URL trang, vd "File:Ha_Long_Bay.jpg"; null nếu không phải Commons.</summary>
    public static string? FileTitle(string sourceUrl)
    {
        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri) || uri.Host != "commons.wikimedia.org") return null;
        const string prefix = "/wiki/";
        if (!uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var title = Uri.UnescapeDataString(uri.AbsolutePath[prefix.Length..]);
        return title.StartsWith("File:", StringComparison.Ordinal) ? title : null;
    }

    public async Task<Image> FetchAsync(string fileTitle, int width, CancellationToken ct)
    {
        var api = "https://commons.wikimedia.org/w/api.php?action=query&format=json&prop=imageinfo&iiprop=url"
                  + $"&iiurlwidth={width}&titles={Uri.EscapeDataString(fileTitle)}";
        using var doc = JsonDocument.Parse(await _http.GetStringAsync(api, ct));
        var info = doc.RootElement.GetProperty("query").GetProperty("pages").EnumerateObject().First().Value;
        if (!info.TryGetProperty("imageinfo", out var arr))
            throw new InvalidOperationException($"Không tìm thấy {fileTitle} trên Commons.");
        var ii = arr[0];
        var url = ii.TryGetProperty("thumburl", out var t) ? t.GetString()! : ii.GetProperty("url").GetString()!;
        var w = ii.TryGetProperty("thumbwidth", out var tw) ? tw.GetInt32() : ii.GetProperty("width").GetInt32();
        var h = ii.TryGetProperty("thumbheight", out var th) ? th.GetInt32() : ii.GetProperty("height").GetInt32();

        using var res = await _http.GetAsync(url, ct);
        res.EnsureSuccessStatusCode();
        var data = await res.Content.ReadAsByteArrayAsync(ct);
        return new Image(data, res.Content.Headers.ContentType?.MediaType ?? "image/jpeg", w, h);
    }
}
