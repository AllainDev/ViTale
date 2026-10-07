using System.Security.Cryptography;
using System.Text;

namespace WebApi.Security;

/// <summary>V26/V27: SHA-256(IP + env salt) — không lưu IP thô.</summary>
public static class ClientIpHasher
{
    public static string? HashOrNull(string? raw, IConfiguration config)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        var salt = config.GetValue<string>("GUEST_IP_HASH_KEY");
        var input = salt is null ? raw : $"{salt}:{raw}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}