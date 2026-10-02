using Domain.Entities;
using Domain.Enums;

namespace Domain.Tests.Entities;

/// <summary>V07: trạng thái mã QR tính theo 01-CONTRACTS B.7 (Revoked → Claimed → Expired → Available).</summary>
public class DollTokenStatusTests
{
    private static DollToken NewToken(DateTime? expiresAt = null) =>
        new(Guid.NewGuid(), "VID-TEST-" + Guid.NewGuid().ToString("N")[..10], expiresAt ?? DateTime.UtcNow.AddYears(1));

    [Fact]
    public void NewToken_IsAvailable()
    {
        Assert.Equal(DollTokenStatus.Available, NewToken().StatusAt(DateTime.UtcNow));
    }

    [Fact]
    public void ExpiredToken_IsExpired()
    {
        var t = NewToken(DateTime.UtcNow.AddMinutes(-1));
        Assert.Equal(DollTokenStatus.Expired, t.StatusAt(DateTime.UtcNow));
    }

    [Fact]
    public void ClaimedToken_IsClaimed_AndMarkedUsed()
    {
        var t = NewToken();
        t.Claim(Guid.NewGuid());
        Assert.Equal(DollTokenStatus.Claimed, t.StatusAt(DateTime.UtcNow));
        Assert.True(t.IsUsed);
        Assert.NotNull(t.UsedAt);
    }

    [Fact]
    public void RevokeAfterClaim_IsRevoked()
    {
        var t = NewToken();
        t.Claim(Guid.NewGuid());
        t.Revoke("lost", DateTime.UtcNow);
        Assert.Equal(DollTokenStatus.Revoked, t.StatusAt(DateTime.UtcNow));
        Assert.Equal("lost", t.RevokeReason);
    }

    [Fact]
    public void ClaimAfterRevoke_Throws()
    {
        var t = NewToken();
        t.Revoke("misprint", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => t.Claim(Guid.NewGuid()));
    }

    [Fact]
    public void RevokeTwice_Throws()
    {
        var t = NewToken();
        t.Revoke("misprint", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => t.Revoke("again", DateTime.UtcNow));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RevokeWithEmptyReason_Throws(string reason)
    {
        var t = NewToken();
        Assert.Throws<ArgumentException>(() => t.Revoke(reason, DateTime.UtcNow));
    }

    [Fact]
    public void SetOrigin_TrimsAndCapsBatchLabel()
    {
        var t = NewToken();
        var staff = Guid.NewGuid();
        t.SetOrigin("  " + new string('x', 80) + "  ", staff);
        Assert.Equal(64, t.BatchLabel!.Length);
        Assert.Equal(staff, t.CreatedByStaffId);
    }
}
