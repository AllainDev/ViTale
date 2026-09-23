using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.Interfaces.Services;
using Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;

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

    // ── Hạn sử dụng (F-014): khoá chặt chính lỗ hổng CRITICAL-1 ───────────────

    private static string SignedToken(
        DateTime notBefore, DateTime expires, Guid? tid = null,
        string secret = Secret, string alg = SecurityAlgorithms.HmacSha256)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var claims = new List<Claim>();
        if (tid.HasValue) claims.Add(new Claim("tid", tid.Value.ToString()));
        claims.Add(new Claim("reg", "true"));
        var jwt = new JwtSecurityToken("vitale.vn", "app.vitale.vn", claims, notBefore, expires,
            new SigningCredentials(key, alg));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    [Fact]
    public void GenerateJwt_AccessToken_Lives15Minutes()
    {
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(Sut().GenerateJwt(Guid.NewGuid(), null, false));
        Assert.Equal(15 * 60, (jwt.ValidTo - jwt.ValidFrom).TotalSeconds, 0);
    }

    [Fact]
    public void GenerateAdminJwt_Lives24Hours()
    {
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(Sut().GenerateAdminJwt(Guid.NewGuid(), "admin"));
        Assert.Equal(24 * 60 * 60, (jwt.ValidTo - jwt.ValidFrom).TotalSeconds, 0);
    }

    [Fact]
    public void ValidateJwt_ReturnsNull_ForExpiredToken_ButValidateExpiredJwt_ReadsIt()
    {
        var sut = Sut();
        var id = Guid.NewGuid();
        var expired = SignedToken(DateTime.UtcNow.AddMinutes(-20), DateTime.UtcNow.AddMinutes(-5), id);

        Assert.Null(sut.ValidateJwt(expired));

        var result = sut.ValidateExpiredJwt(expired);
        Assert.NotNull(result);
        Assert.Equal(id, result!.Id);
    }

    [Fact]
    public void ValidateJwt_ReturnsNull_ForTokenExpiredOneDayAgo()
    {
        // Trước TASK-04, cửa sổ 30 ngày khiến token này vẫn được chấp nhận
        var dayOld = SignedToken(DateTime.UtcNow.AddDays(-1).AddMinutes(-15), DateTime.UtcNow.AddDays(-1), Guid.NewGuid());
        Assert.Null(Sut().ValidateJwt(dayOld));
    }

    [Fact]
    public void BothValidators_ReturnNull_ForWrongSecret()
    {
        var sut = Sut();
        var forged = SignedToken(DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(10), Guid.NewGuid(),
            secret: Secret + "-attacker");

        Assert.Null(sut.ValidateJwt(forged));
        Assert.Null(sut.ValidateExpiredJwt(forged));
    }

    [Fact]
    public void ValidateJwt_ReturnsNull_ForNonHs256Algorithm()
    {
        var hs512 = SignedToken(DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(10), Guid.NewGuid(),
            secret: Secret + Secret, alg: SecurityAlgorithms.HmacSha512);
        Assert.Null(Sut().ValidateJwt(hs512));
    }

    [Fact]
    public void ValidateJwt_ReturnsNull_WhenTidClaimMissing()
    {
        var noTid = SignedToken(DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(10), tid: null);
        Assert.Null(Sut().ValidateJwt(noTid));
    }
}
