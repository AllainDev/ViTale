namespace WebApi.Security;

/// <summary>V07: link in trên mã QR búp bê. Token nằm sau dấu # nên không lọt vào log máy chủ/Referer.</summary>
public static class QrUrls
{
    public static string For(IConfiguration cfg, string token)
    {
        var baseUrl = (cfg["FrontendUrl"] ?? "http://localhost:3000").TrimEnd('/');
        return $"{baseUrl}/scan#t={Uri.EscapeDataString(token)}";
    }
}
