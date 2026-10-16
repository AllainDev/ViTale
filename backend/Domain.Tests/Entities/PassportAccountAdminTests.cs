using FluentAssertions;
using Domain.Entities;
using Domain.Common;

namespace Domain.Tests.Entities;

/// <summary>V15: khoá có lý do, xoá mềm / khôi phục / ẩn danh, đổi email qua admin, tạo user qua admin.</summary>
public class PassportAccountAdminTests
{
    [Fact]
    public void LockWithReason_RequiresReason()
    {
        var a = PassportAccount.CreateWithEmailPassword("a@example.com", "hash", "Anna");
        Assert.Throws<ArgumentException>(() => a.LockWithReason("", DateTime.UtcNow));
        Assert.Throws<ArgumentException>(() => a.LockWithReason("   ", DateTime.UtcNow));
        Assert.Throws<ArgumentException>(() => a.LockWithReason(new string('x', 301), DateTime.UtcNow));
    }

    [Fact]
    public void LockWithReason_SetsFieldsAndTimestamp()
    {
        var a = PassportAccount.CreateWithEmailPassword("a@example.com", "hash", "Anna");
        var now = DateTime.UtcNow;
        a.LockWithReason("abuse", now);
        a.LockReason.Should().Be("abuse");
        a.LockedAt.Should().Be(now);
        a.IsLocked.Should().BeTrue();
    }

    [Fact]
    public void UnlockAccount_ThrowsWhenDeleted()
    {
        var a = PassportAccount.CreateWithEmailPassword("a@example.com", "hash", "Anna");
        a.SoftDelete(DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => a.UnlockAccount());
    }

    [Fact]
    public void Anonymize_RequiresSoftDelete()
    {
        var a = PassportAccount.CreateWithEmailPassword("a@example.com", "hash", "Anna");
        Assert.Throws<InvalidOperationException>(() => a.Anonymize(DateTime.UtcNow));
        a.SoftDelete(DateTime.UtcNow);
        var now = DateTime.UtcNow;
        a.Anonymize(now);
        a.AnonymizedAt.Should().Be(now);
        a.PasswordHash.Should().BeNull();
        a.OAuthProvider.Should().BeNull();
        a.OAuthUserId.Should().BeNull();
        a.Email.Should().StartWith("deleted-").And.EndWith("@anonymized.invalid");
        a.EmailVerificationToken.Should().BeNull();
        a.PasswordResetToken.Should().BeNull();
        a.FullName.Should().BeNull();
    }

    [Fact]
    public void Restore_AfterAnonymize_Throws()
    {
        var a = PassportAccount.CreateWithEmailPassword("a@example.com", "hash", "Anna");
        a.SoftDelete(DateTime.UtcNow);
        a.Anonymize(DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => a.Restore());
    }

    [Fact]
    public void Restore_AfterSoftDelete_ResetsFlags()
    {
        var a = PassportAccount.CreateWithEmailPassword("a@example.com", "hash", "Anna");
        a.SoftDelete(DateTime.UtcNow);
        a.Restore();
        a.DeletedAt.Should().BeNull();
        a.IsLocked.Should().BeFalse();
        a.LockReason.Should().BeNull();
    }

    [Fact]
    public void ChangeEmailByAdmin_ResetsVerificationAndMintsToken()
    {
        var a = PassportAccount.CreateWithEmailPassword("a@example.com", "hash", "Anna");
        a.MarkEmailVerified();
        var raw = a.ChangeEmailByAdmin("NEW@example.com");
        a.Email.Should().Be("new@example.com");
        a.IsEmailVerified.Should().BeFalse();
        a.EmailVerificationToken.Should().Be(TokenHash.Sha256Hex(raw), "V4-26: DB chỉ giữ SHA-256 của token gốc");
        a.EmailVerificationTokenExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public void CreateByAdmin_HasResetTokenWithin72Hours()
    {
        var a = PassportAccount.CreateByAdmin("a@example.com", "Anna", out var raw);
        a.IsEmailVerified.Should().BeFalse();
        a.PasswordHash.Should().BeNull();
        raw.Should().MatchRegex("^[0-9a-f]{32}$");
        a.PasswordResetToken.Should().Be(TokenHash.Sha256Hex(raw), "V4-26: DB chỉ giữ SHA-256 của token gốc");
        var expectedExpiry = DateTime.UtcNow.AddHours(72);
        a.PasswordResetTokenExpiresAt.Should().BeCloseTo(expectedExpiry, precision: TimeSpan.FromMinutes(1));
    }
}