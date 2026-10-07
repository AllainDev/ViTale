using System.Text;
using FluentAssertions;
using Infrastructure.Security;

namespace Domain.Tests.Services;

/// <summary>V04 — RFC 6238 TOTP vector chuẩn + các tình huống biên.</summary>
public class TotpTests
{
    private static readonly byte[] RfcKey = Encoding.ASCII.GetBytes("12345678901234567890");

    [Theory]
    [InlineData(59,            "94287082")]
    [InlineData(1111111109,    "07081804")]
    [InlineData(1111111111,    "14050471")]
    [InlineData(1234567890,    "89005924")]
    [InlineData(2000000000,    "69279037")]
    public void Compute_Rfc6238Vectors(long unixSeconds, string expected)
    {
        var code = Totp.Compute(RfcKey, unixSeconds / Totp.StepSeconds, 8);
        code.Should().Be(expected);
    }

    [Fact]
    public void Base32_RoundTrip()
    {
        var data = new byte[20];
        System.Security.Cryptography.RandomNumberGenerator.Fill(data);
        var encoded = Base32.Encode(data);
        Base32.Decode(encoded).Should().Equal(data);
        // Thử đoạn ngắn
        Base32.Encode("foobar"u8.ToArray()).Should().Be("MZXW6YTBOI");
    }

    [Fact]
    public void Verify_AcceptsCurrentStepAndTolerance()
    {
        var secret = Totp.GenerateSecret();
        var key = Base32.Decode(secret);
        var now = DateTimeOffset.FromUnixTimeSeconds(60 * Totp.StepSeconds);  // đúng bước
        var currentCode = Totp.Compute(key, Totp.StepAt(now));

        Totp.Verify(key, currentCode, now, lastUsedStep: null).Should().NotBeNull();
        // ±1 bước
        Totp.Verify(key, currentCode, now.AddSeconds(-Totp.StepSeconds), null).Should().NotBeNull();
        Totp.Verify(key, currentCode, now.AddSeconds(Totp.StepSeconds), null).Should().NotBeNull();
        // ±2 bước ⇒ từ chối
        Totp.Verify(key, currentCode, now.AddSeconds(-2 * Totp.StepSeconds), null).Should().BeNull();
        Totp.Verify(key, currentCode, now.AddSeconds(2 * Totp.StepSeconds), null).Should().BeNull();
    }

    [Fact]
    public void Verify_RejectsAlreadyUsedStep()
    {
        var secret = Totp.GenerateSecret();
        var key = Base32.Decode(secret);
        var now = DateTimeOffset.FromUnixTimeSeconds(60 * Totp.StepSeconds);
        var code = Totp.Compute(key, Totp.StepAt(now));

        Totp.Verify(key, code, now, lastUsedStep: null).Should().NotBeNull();
        // Đã dùng ở bước current ⇒ bước cũ hơn bị từ chối
        Totp.Verify(key, code, now, lastUsedStep: Totp.StepAt(now)).Should().BeNull();
    }

    [Fact]
    public void Verify_Null_OnBadLength()
    {
        var key = new byte[20];
        Totp.Verify(key, "12345", DateTimeOffset.UtcNow, null).Should().BeNull();
        Totp.Verify(key, "abcdef", DateTimeOffset.UtcNow, null).Should().BeNull();
        Totp.Verify(key, "", DateTimeOffset.UtcNow, null).Should().BeNull();
    }

    [Fact]
    public void BuildOtpAuthUri_HasCorrectFormat()
    {
        var uri = Totp.BuildOtpAuthUri("admin", "JBSWY3DPEHPK3PXP");
        uri.Should().StartWith("otpauth://totp/");
        uri.Should().Contain("secret=JBSWY3DPEHPK3PXP");
        uri.Should().Contain("issuer=ViTale%20Admin");
    }
}