using FluentAssertions;
using Infrastructure.Services;

namespace Domain.Tests.Services;

/// <summary>F-034: Argon2id + đọc được hash BCrypt cũ + đánh dấu cần băm lại.</summary>
public class PasswordHasherTests
{
    [Fact]
    public void Hash_ProducesPhcArgon2idString_WithOwaspParameters()
    {
        var hash = PasswordHasher.Hash("SecurePass123!");
        hash.Should().StartWith("$argon2id$v=19$m=19456,t=2,p=1$");
        hash.Split('$').Should().HaveCount(6);
    }

    [Fact]
    public void Verify_RoundTrips_AndRejectsWrongPassword()
    {
        var hash = PasswordHasher.Hash("SecurePass123!");
        PasswordHasher.Verify("SecurePass123!", hash).Should().BeTrue();
        PasswordHasher.Verify("SecurePass123?", hash).Should().BeFalse();
    }

    [Fact]
    public void Hash_UsesRandomSalt() =>
        PasswordHasher.Hash("same").Should().NotBe(PasswordHasher.Hash("same"));

    [Fact]
    public void Verify_UsesTheWholePassword_NoTruncationAt72Bytes()
    {
        var hash = PasswordHasher.Hash(new string('x', 72) + "AAAA");
        PasswordHasher.Verify(new string('x', 72) + "BBBB", hash).Should().BeFalse();
    }

    [Fact]
    public void Verify_HandlesUnicodePassphrases()
    {
        var hash = PasswordHasher.Hash("Xin chào Hà Nội 2026!");
        PasswordHasher.Verify("Xin chào Hà Nội 2026!", hash).Should().BeTrue();
        PasswordHasher.Verify("Xin chao Ha Noi 2026!", hash).Should().BeFalse();
    }

    [Fact]
    public void Verify_AcceptsLegacyBCrypt_AndFlagsItForRehash()
    {
        var legacy = BCrypt.Net.BCrypt.HashPassword("DevPass123!", workFactor: 4);
        PasswordHasher.Verify("DevPass123!", legacy).Should().BeTrue();
        PasswordHasher.Verify("wrong", legacy).Should().BeFalse();
        PasswordHasher.NeedsRehash(legacy).Should().BeTrue();
    }

    [Fact]
    public void NeedsRehash_IsFalseForCurrentParameters_AndTrueForWeakerOnes()
    {
        PasswordHasher.NeedsRehash(PasswordHasher.Hash("x")).Should().BeFalse();
        PasswordHasher.NeedsRehash("$argon2id$v=19$m=4096,t=1,p=1$c2FsdHNhbHRzYWx0$aGFzaGhhc2hoYXNoaGFzaA").Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("plain-text-password")]
    [InlineData("$argon2id$v=19$m=19456,t=2,p=1$not-base64!$@@")]
    [InlineData("$argon2id$v=19$m=99999999,t=2,p=1$c2FsdHNhbHRzYWx0$aGFzaGhhc2hoYXNoaGFzaA")] // đòi 95 GiB ⇒ từ chối, không treo
    public void Verify_RejectsMalformedOrAbusiveHashes(string? stored) =>
        PasswordHasher.Verify("anything", stored).Should().BeFalse();
}
