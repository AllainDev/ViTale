using System.Net;
using System.Net.Http.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V4-02: luồng đăng nhập Google/Facebook — chiếm tài khoản trước (S1), email chưa xác minh, không email (N2), gắn nhầm traveler (N3).</summary>
[Collection("api")]
public class OAuthSignInTests
{
    private const string OldPassword = "IntegrationTest123!";
    private readonly ViTaleApiFactory _factory;
    public OAuthSignInTests(ViTaleApiFactory factory) => _factory = factory;

    private static string NewEmail(string tag) => $"itest-oauth-{tag}-{Guid.NewGuid():N}@example.com";
    private static string NewUid() => Guid.NewGuid().ToString("N");

    /// <summary>Tạo tài khoản email/mật khẩu + 1 traveler liên kết + 1 refresh token còn hạn.</summary>
    private async Task<(Guid AccountId, Guid TravelerId)> SeedEmailAccountAsync(string email, bool verified)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IAuthenticationService>().HashPassword(OldPassword);
        var account = PassportAccount.CreateWithEmailPassword(email, hash, "Old Owner");
        if (verified) account.MarkEmailVerified();
        var traveler = Traveler.CreateAnonymous(NewUid()[..12]);
        traveler.LinkAccount(account.Id);
        db.PassportAccounts.Add(account);
        db.Travelers.Add(traveler);
        db.RefreshTokens.Add(RefreshToken.Issue(traveler.Id, NewUid(), DateTime.UtcNow.AddDays(7), null));
        await db.SaveChangesAsync();
        return (account.Id, traveler.Id);
    }

    private async Task<Guid> SeedAnonymousTravelerAsync() =>
        await _factory.WithDbAsync(async db =>
        {
            var t = Traveler.CreateAnonymous(NewUid()[..12]);
            db.Travelers.Add(t);
            await db.SaveChangesAsync();
            return t.Id;
        });

    /// <summary>Gọi service trong 1 scope, traveler hiện tại được tải bằng chính DbContext của scope (như middleware).</summary>
    private async Task<(PassportAccount Account, Traveler Traveler)> ResolveAsync(OAuthIdentity id, Guid currentTravelerId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var current = await db.Travelers.SingleAsync(t => t.Id == currentTravelerId);
        return await scope.ServiceProvider.GetRequiredService<IOAuthSignInService>().ResolveAsync(id, current, CancellationToken.None);
    }

    [Fact]
    public async Task UnverifiedEmailAccount_IsClaimedByOAuth_PasswordCleared_SessionsRevoked_TravelersUnlinked()
    {
        var email = NewEmail("claim");
        var (accountId, oldTravelerId) = await SeedEmailAccountAsync(email, verified: false);
        var currentId = await SeedAnonymousTravelerAsync();

        var (account, traveler) = await ResolveAsync(new OAuthIdentity(OAuthProvider.Google, NewUid(), email, true, "Victim"), currentId);

        account.Id.Should().Be(accountId);
        traveler.Id.Should().Be(currentId);
        var state = await _factory.WithDbAsync(async db => new
        {
            Account = await db.PassportAccounts.AsNoTracking().SingleAsync(a => a.Id == accountId),
            OldTraveler = await db.Travelers.AsNoTracking().SingleAsync(t => t.Id == oldTravelerId),
            NewTraveler = await db.Travelers.AsNoTracking().SingleAsync(t => t.Id == currentId),
            LiveTokens = await db.RefreshTokens.CountAsync(t => t.TravelerId == oldTravelerId && t.RevokedAt == null),
        });
        state.Account.PasswordHash.Should().BeNull("mật khẩu của người đăng ký trước phải mất hiệu lực (S1)");
        state.Account.IsEmailVerified.Should().BeTrue();
        state.Account.EmailVerificationToken.Should().BeNull();
        state.Account.OAuthProvider.Should().Be(OAuthProvider.Google);
        state.LiveTokens.Should().Be(0, "mọi phiên cũ của người đăng ký trước phải bị thu hồi");
        state.OldTraveler.LinkedAccountId.Should().BeNull();
        state.OldTraveler.IsAnonymous.Should().BeTrue();
        state.NewTraveler.LinkedAccountId.Should().Be(accountId);

        var login = await _factory.CreateCookieClient().PostAsJsonAsync("/api/v1/auth/login",
            new { email, password = OldPassword });
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task VerifiedEmailAccount_WithoutProvider_KeepsPassword_AndReusesItsTraveler()
    {
        var email = NewEmail("link");
        var (accountId, ownTravelerId) = await SeedEmailAccountAsync(email, verified: true);
        var currentId = await SeedAnonymousTravelerAsync();

        var (account, traveler) = await ResolveAsync(new OAuthIdentity(OAuthProvider.Google, NewUid(), email, true, null), currentId);

        account.Id.Should().Be(accountId);
        account.PasswordHash.Should().NotBeNull();
        account.OAuthProvider.Should().Be(OAuthProvider.Google);
        traveler.Id.Should().Be(ownTravelerId, "tài khoản đã có traveler ⇒ dùng traveler đó, không tạo traveler thứ hai");
        var current = await _factory.WithDbAsync(db => db.Travelers.AsNoTracking().SingleAsync(t => t.Id == currentId));
        current.LinkedAccountId.Should().BeNull();
        (await _factory.WithDbAsync(db => db.Travelers.CountAsync(t => t.LinkedAccountId == accountId))).Should().Be(1);
    }

    [Fact]
    public async Task GoogleEmailUnverified_Throws_AndChangesNothing()
    {
        var email = NewEmail("unverified");
        var (accountId, _) = await SeedEmailAccountAsync(email, verified: false);
        var currentId = await SeedAnonymousTravelerAsync();

        var act = () => ResolveAsync(new OAuthIdentity(OAuthProvider.Google, NewUid(), email, false, null), currentId);

        (await act.Should().ThrowAsync<AppException>()).Which.Code.Should().Be("OAUTH_EMAIL_UNVERIFIED");
        var account = await _factory.WithDbAsync(db => db.PassportAccounts.AsNoTracking().SingleAsync(a => a.Id == accountId));
        account.PasswordHash.Should().NotBeNull();
        account.OAuthProvider.Should().BeNull();
        account.IsEmailVerified.Should().BeFalse();
    }

    [Fact]
    public async Task NoEmail_Throws_AndCreatesNoAccount()
    {
        var uid = NewUid();
        var currentId = await SeedAnonymousTravelerAsync();

        var act = () => ResolveAsync(new OAuthIdentity(OAuthProvider.Facebook, uid, null, null, "No Email"), currentId);

        (await act.Should().ThrowAsync<AppException>()).Which.Code.Should().Be("OAUTH_EMAIL_REQUIRED");
        (await _factory.WithDbAsync(db => db.PassportAccounts.CountAsync(a => a.OAuthUserId == uid))).Should().Be(0);
    }

    [Fact]
    public async Task SignedInAsA_ThenOAuthNewAccountB_DoesNotMoveTravelerOfA()
    {
        var (accountA, travelerA) = await SeedEmailAccountAsync(NewEmail("a"), verified: true);

        var (accountB, travelerB) = await ResolveAsync(
            new OAuthIdentity(OAuthProvider.Google, NewUid(), NewEmail("b"), true, "B"), travelerA);

        accountB.Id.Should().NotBe(accountA);
        travelerB.Id.Should().NotBe(travelerA);
        travelerB.LinkedAccountId.Should().Be(accountB.Id);
        var a = await _factory.WithDbAsync(db => db.Travelers.AsNoTracking().SingleAsync(t => t.Id == travelerA));
        a.LinkedAccountId.Should().Be(accountA, "traveler của A không được chuyển sang B (N3)");
    }

    [Fact]
    public async Task SignedInAsA_ThenOAuthExistingAccountB_GetsTravelerOfB()
    {
        var (accountA, travelerA) = await SeedEmailAccountAsync(NewEmail("a2"), verified: true);
        var uid = NewUid();
        var anon = await SeedAnonymousTravelerAsync();
        var (accountB, travelerB) = await ResolveAsync(new OAuthIdentity(OAuthProvider.Google, uid, NewEmail("b2"), true, "B"), anon);

        var (again, traveler) = await ResolveAsync(new OAuthIdentity(OAuthProvider.Google, uid, accountB.Email, true, "B"), travelerA);

        again.Id.Should().Be(accountB.Id);
        traveler.Id.Should().Be(travelerB.Id, "đăng nhập B trên máy đang là A ⇒ phiên phải là traveler của B");
        var a = await _factory.WithDbAsync(db => db.Travelers.AsNoTracking().SingleAsync(t => t.Id == travelerA));
        a.LinkedAccountId.Should().Be(accountA);
    }

    [Fact]
    public async Task LoginWithUnknownProvider_RedirectsToAuthFailed()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var res = await client.GetAsync("/api/v1/auth/login/abc");

        res.StatusCode.Should().Be(HttpStatusCode.Redirect);
        res.Headers.Location!.ToString().Should().EndWith("/auth/callback?error=auth_failed");
    }
}
