using Domain.Entities;

namespace Domain.Tests.Entities;

public class RefreshTokenTests
{
    private static RefreshToken Make(int daysValid = 30) =>
        RefreshToken.Issue(Guid.NewGuid(), new string('A', 64), DateTime.UtcNow.AddDays(daysValid), "127.0.0.1");

    [Fact]
    public void Issue_CreatesActiveToken()
    {
        var t = Make();
        Assert.True(t.IsActive);
        Assert.False(t.IsRevoked);
        Assert.False(t.IsExpired);
        Assert.NotEqual(Guid.Empty, t.Id);
    }

    [Fact]
    public void Issue_Throws_OnEmptyTravelerId() =>
        Assert.Throws<ArgumentException>(() =>
            RefreshToken.Issue(Guid.Empty, "hash", DateTime.UtcNow.AddDays(1), null));

    [Fact]
    public void Issue_Throws_OnBlankHash() =>
        Assert.Throws<ArgumentException>(() =>
            RefreshToken.Issue(Guid.NewGuid(), "   ", DateTime.UtcNow.AddDays(1), null));

    [Fact]
    public void Revoke_MakesInactive_AndRecordsSuccessor()
    {
        var t = Make();
        var next = Guid.NewGuid();

        t.Revoke(next);

        Assert.True(t.IsRevoked);
        Assert.False(t.IsActive);
        Assert.Equal(next, t.ReplacedByTokenId);
    }

    [Fact]
    public void Revoke_IsIdempotent()
    {
        var t = Make();
        t.Revoke();
        var firstRevokedAt = t.RevokedAt;

        t.Revoke(Guid.NewGuid());

        Assert.Equal(firstRevokedAt, t.RevokedAt);
        Assert.Null(t.ReplacedByTokenId);
    }

    [Fact]
    public void ExpiredToken_IsNotActive()
    {
        var t = RefreshToken.Issue(Guid.NewGuid(), "hash", DateTime.UtcNow.AddSeconds(-1), null);
        Assert.True(t.IsExpired);
        Assert.False(t.IsActive);
    }
}
