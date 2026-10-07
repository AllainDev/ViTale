using System.Security.Cryptography;
using System.Text;

namespace WebApi.Security;

/// <summary>V3-04: kiểm header <c>X-ViTale-Proxy</c> do Pages Function gửi (so sánh thời gian hằng, hỗ trợ 2 secret để xoay vòng).</summary>
public static class ProxySecret
{
    public const string Header = "X-ViTale-Proxy";

    public static byte[][] Parse(string? csv) =>
        (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Encoding.UTF8.GetBytes).ToArray();

    public static bool Matches(string? provided, byte[][] secrets)
    {
        if (string.IsNullOrEmpty(provided) || secrets.Length == 0) return false;
        var bytes = Encoding.UTF8.GetBytes(provided);
        var ok = false;
        foreach (var s in secrets) ok |= CryptographicOperations.FixedTimeEquals(bytes, s);
        return ok;
    }
}
