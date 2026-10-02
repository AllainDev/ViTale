using System.Security.Cryptography;
using FluentAssertions;
using Infrastructure.Security;

namespace Domain.Tests.Services;

public class SecretProtectorTests
{
    private static byte[] MakeKey(int len) => Enumerable.Range(1, len).Select(i => (byte)i).ToArray();

    [Fact]
    public void RoundTrip_ReturnsOriginal()
    {
        var p = new SecretProtector(MakeKey(32));
        var plain = "JBSWY3DPEHPK3PXP-secret-base32";
        var enc = p.Protect(plain);
        p.Unprotect(enc).Should().Be(plain);
    }

    [Fact]
    public void Protect_Produces_Different_Output_Each_Call()
    {
        var p = new SecretProtector(MakeKey(32));
        p.Protect("same").Should().NotBe(p.Protect("same"));
    }

    [Fact]
    public void TamperedPayload_Throws()
    {
        var p = new SecretProtector(MakeKey(32));
        var enc = p.Protect("hello");
        var bytes = Convert.FromBase64String(enc[3..]);
        bytes[^1] ^= 0xFF; // sửa 1 byte ở cuối ciphertext
        var tampered = "v1." + Convert.ToBase64String(bytes);
        Action act = () => p.Unprotect(tampered);
        act.Should().Throw<CryptographicException>();
    }

    [Fact]
    public void Constructor_RejectsNon32ByteKey()
    {
        Action act = () => new SecretProtector(MakeKey(16));
        act.Should().Throw<ArgumentException>();
    }
}