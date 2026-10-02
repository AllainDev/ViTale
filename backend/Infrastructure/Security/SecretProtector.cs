using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Security;

/// <summary>Mã hoá bí mật TOTP trước khi lưu DB. Định dạng: "v1." + base64(nonce12 | tag16 | ciphertext).</summary>
public sealed class SecretProtector
{
    private readonly byte[] _key;

    public SecretProtector(byte[] key)
    {
        if (key.Length != 32) throw new ArgumentException("STAFF_SECRET_KEY must decode to exactly 32 bytes.");
        _key = key;
    }

    public static SecretProtector FromBase64(string? base64)
    {
        if (string.IsNullOrWhiteSpace(base64)) throw new InvalidOperationException("STAFF_SECRET_KEY is missing.");
        return new SecretProtector(Convert.FromBase64String(base64.Trim()));
    }

    public string Protect(string plaintext)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var pt = Encoding.UTF8.GetBytes(plaintext);
        var ct = new byte[pt.Length];
        var tag = new byte[16];
        using (var aes = new AesGcm(_key, 16)) aes.Encrypt(nonce, pt, ct, tag);
        var all = new byte[12 + 16 + ct.Length];
        nonce.CopyTo(all, 0); tag.CopyTo(all, 12); ct.CopyTo(all, 28);
        return "v1." + Convert.ToBase64String(all);
    }

    public string Unprotect(string payload)
    {
        if (!payload.StartsWith("v1.", StringComparison.Ordinal)) throw new CryptographicException("Unknown secret format.");
        var all = Convert.FromBase64String(payload[3..]);
        if (all.Length < 28) throw new CryptographicException("Secret payload too short.");
        var nonce = all.AsSpan(0, 12);
        var tag = all.AsSpan(12, 16);
        var ct = all.AsSpan(28);
        var pt = new byte[ct.Length];
        using (var aes = new AesGcm(_key, 16)) aes.Decrypt(nonce, ct, tag, pt);
        return Encoding.UTF8.GetString(pt);
    }
}