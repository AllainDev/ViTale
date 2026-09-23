using Application.Interfaces.Services;
using Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Domain.Tests.Services;

public class JwtAuthServiceTests : IDisposable
{
    private const string Secret = "unit-test-jwt-secret-at-least-32-bytes-long-aaaaaa";

    public JwtAuthServiceTests() => Environment.SetEnvironmentVariable("JWT_SECRET", Secret);
    public void Dispose()  => Environment.SetEnvironmentVariable("JWT_SECRET", null);

    private static JwtAuthService Sut() => new(NullLogger<JwtAuthService>.Instance);

    [Fact]
    public void ValidateJwt_ReturnsResult_ForFreshToken()
    {
        var sut = Sut();
        var id = Guid.NewGuid();
        var token = sut.GenerateJwt(id, "a@b.com", true);

        var result = sut.ValidateJwt(token);

        Assert.NotNull(result);
        Assert.Equal(id, result!.Id);
        Assert.True(result.IsRegistered);
        Assert.Equal("Traveler", result.Role);
    }

    [Fact]
    public void ValidateJwt_ReturnsNull_ForTamperedSignature()
    {
        var sut = Sut();
        var token = sut.GenerateJwt(Guid.NewGuid(), "a@b.com", true);
        var tampered = token[..^4] + "AAAA";

        Assert.Null(sut.ValidateJwt(tampered));
    }

    [Fact]
    public void ValidateJwt_ReturnsNull_ForGarbage()
    {
        var sut = Sut();
        Assert.Null(sut.ValidateJwt("not-a-jwt"));
        Assert.Null(sut.ValidateJwt(""));
    }

    [Fact]
    public void GenerateRefreshToken_IsUrlSafe_AndUnique()
    {
        var sut = Sut();
        var a = sut.GenerateRefreshToken();
        var b = sut.GenerateRefreshToken();

        Assert.NotEqual(a, b);
        Assert.DoesNotContain('+', a);
        Assert.DoesNotContain('/', a);
        Assert.DoesNotContain('=', a);
        Assert.True(a.Length >= 80);
    }

    [Fact]
    public void HashRefreshToken_IsDeterministic_And64HexChars()
    {
        var sut = Sut();
        var raw = sut.GenerateRefreshToken();

        var h1 = sut.HashRefreshToken(raw);
        var h2 = sut.HashRefreshToken(raw);

        Assert.Equal(h1, h2);
        Assert.Equal(64, h1.Length);
        Assert.Matches("^[0-9A-F]{64}$", h1);
        Assert.NotEqual(raw, h1);
    }
}
