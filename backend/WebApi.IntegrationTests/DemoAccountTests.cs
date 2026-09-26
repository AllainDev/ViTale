using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>
/// F-033: tài khoản demo dev@vitale.vn được seed có chủ đích để demo và PHẢI có sẵn
/// búp bê (frontend mở chat 3D khi gamification/status trả ownedDolls không rỗng).
/// Kiểm tra ở tầng DB để không tiêu hạn mức rate limit của /auth/login.
/// </summary>
[Collection("api")]
public class DemoAccountTests
{
    private readonly ViTaleApiFactory _factory;
    public DemoAccountTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task DemoAccount_IsVerified_AndOwnsADoll()
    {
        _ = _factory.CreateClient(); // dựng host ⇒ chạy migration + seeder

        var state = await _factory.WithDbAsync(async db =>
        {
            var account = await db.PassportAccounts.SingleAsync(a => a.Email == "dev@vitale.vn");
            var traveler = await db.Travelers.SingleAsync(t => t.LinkedAccountId == account.Id);
            var dolls = await db.DollTokens.CountAsync(t => t.UserId == traveler.Id && t.ClaimedAt != null);
            return new { account.IsEmailVerified, dolls };
        });

        state.IsEmailVerified.Should().BeTrue("tài khoản demo phải đăng nhập được ngay");
        state.dolls.Should().BeGreaterThan(0, "tài khoản demo phải có sẵn búp bê để mở khóa chat 3D");
    }
}
