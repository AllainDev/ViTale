using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V10: mở khoá búp bê bằng QR — /me/dolls, búp bê đang chọn (01-CONTRACTS mục D).</summary>
[Collection("api")]
public class DollClaimTests
{
    private const string ModelUrl = "https://r2.example/models/claim-test.glb";

    private readonly ViTaleApiFactory _factory;
    public DollClaimTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>Búp bê + model (có/không file) + <paramref name="count"/> mã sinh qua TokenService thật.</summary>
    private async Task<(Guid ProductId, List<string> Tokens)> SeedDollAsync(bool modelHasFile = true, int count = 3)
    {
        _ = _factory.CreateClient(); // dựng host ⇒ migration + seeder
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();

        var model = Character.CreateEmpty($"Claim {Guid.NewGuid():N}"[..20], null, null, "");
        if (modelHasFile) model.AttachFile(ModelUrl, "models/claim-test.glb", 2048, DateTime.UtcNow);
        db.Characters.Add(model);
        var doll = Product.Create($"Doll {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
        doll.SetModel(model.Id);
        db.Products.Add(doll);
        await db.SaveChangesAsync();

        var tokens = await scope.ServiceProvider.GetRequiredService<ITokenService>()
            .GenerateTokensAsync(doll.Id, count, "itest", null);
        return (doll.Id, tokens.Select(t => t.Token).ToList());
    }

    /// <summary>
    /// Khách đã đăng ký: tạo tài khoản + traveler thẳng trong DB và ký JWT bằng dịch vụ thật —
    /// tránh /auth/login (giới hạn 5 lần/phút/IP dùng chung cho cả bộ test).
    /// </summary>
    private async Task<(HttpClient Client, Guid TravelerId)> RegisteredClientAsync()
    {
        _ = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();

        var email = $"itest-claim-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Claim Test");
        account.MarkEmailVerified();
        db.PassportAccounts.Add(account);
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.Travelers.Add(traveler);
        await db.SaveChangesAsync();

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.GenerateJwt(traveler.Id, email, true));
        return (client, traveler.Id);
    }

    private static Task<HttpResponseMessage> Claim(HttpClient c, string token) =>
        c.PostAsJsonAsync("/api/v1/me/dolls/claim", new { token });

    private static async Task<JsonElement> Json(HttpResponseMessage res) =>
        await res.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string?> ErrorCode(HttpResponseMessage res) =>
        (await Json(res)).GetProperty("errorCode").GetString();

    [Fact]
    public async Task Anonymous_Claim_Returns401_LOGIN_REQUIRED()
    {
        var (_, tokens) = await SeedDollAsync(count: 1);
        var client = _factory.CreateCookieClient();

        var res = await Claim(client, tokens[0]);

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ErrorCode(res)).Should().Be("LOGIN_REQUIRED");
        var status = await _factory.WithDbAsync(db => db.DollTokens.Where(t => t.Token == tokens[0]).Select(t => t.UserId).SingleAsync());
        status.Should().BeNull("khách ẩn danh không được mở khoá");
    }

    [Fact]
    public async Task Claim_Ok_SetsActiveDoll()
    {
        var (productId, tokens) = await SeedDollAsync();
        var (client, travelerId) = await RegisteredClientAsync();

        var res = await Claim(client, tokens[0]);

        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var body = await Json(res);
        body.GetProperty("alreadyOwned").GetBoolean().Should().BeFalse();
        body.GetProperty("doll").GetProperty("productId").GetGuid().Should().Be(productId);
        body.GetProperty("doll").GetProperty("model").GetProperty("url").GetString().Should().Be(ModelUrl);
        body.GetProperty("retroactiveBonusXp").GetInt32().Should().Be(0);

        var mine = await Json(await client.GetAsync("/api/v1/me/dolls"));
        mine.GetProperty("dolls").GetArrayLength().Should().Be(1);
        mine.GetProperty("activeDollId").GetGuid().Should().Be(productId);

        var active = await _factory.WithDbAsync(db => db.Travelers.Where(t => t.Id == travelerId).Select(t => t.ActiveDollId).SingleAsync());
        active.Should().Be(productId);
    }

    [Fact]
    public async Task Claim_Again_SameUser_IsIdempotent()
    {
        var (_, tokens) = await SeedDollAsync(count: 1);
        var (client, _) = await RegisteredClientAsync();

        (await Claim(client, tokens[0])).StatusCode.Should().Be(HttpStatusCode.OK);
        var again = await Claim(client, tokens[0]);

        again.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Json(again)).GetProperty("alreadyOwned").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Claim_OtherUser_Returns409()
    {
        var (_, tokens) = await SeedDollAsync(count: 1);
        var (first, _) = await RegisteredClientAsync();
        var (second, _) = await RegisteredClientAsync();

        (await Claim(first, tokens[0])).StatusCode.Should().Be(HttpStatusCode.OK);
        var res = await Claim(second, tokens[0]);

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ErrorCode(res)).Should().Be("TOKEN_CLAIMED_BY_OTHER");
    }

    [Fact]
    public async Task Claim_Lowercase_Works()
    {
        var (_, tokens) = await SeedDollAsync(count: 1);
        var (client, _) = await RegisteredClientAsync();

        var res = await Claim(client, "  " + tokens[0].ToLowerInvariant() + " ");

        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Claim_BadSignature_Returns400_TOKEN_INVALID()
    {
        var (_, tokens) = await SeedDollAsync(count: 1);
        var (client, _) = await RegisteredClientAsync();
        var last = tokens[0][^1];
        var forged = tokens[0][..^1] + (last == 'A' ? 'B' : 'A');

        var res = await Claim(client, forged);

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrorCode(res)).Should().Be("TOKEN_INVALID");
    }

    [Fact]
    public async Task Claim_Revoked_Returns410()
    {
        var (_, tokens) = await SeedDollAsync(count: 1);
        await _factory.WithDbAsync(async db =>
        {
            var t = await db.DollTokens.SingleAsync(x => x.Token == tokens[0]);
            t.Revoke("in lỗi", DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });
        var (client, _) = await RegisteredClientAsync();

        var res = await Claim(client, tokens[0]);

        res.StatusCode.Should().Be(HttpStatusCode.Gone);
        (await ErrorCode(res)).Should().Be("TOKEN_REVOKED");
    }

    [Fact]
    public async Task Claim_DollWithoutModelFile_Returns409_DOLL_NOT_READY()
    {
        var (_, tokens) = await SeedDollAsync(modelHasFile: false, count: 1);
        var (client, _) = await RegisteredClientAsync();

        var res = await Claim(client, tokens[0]);

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ErrorCode(res)).Should().Be("DOLL_NOT_READY");
        var status = await _factory.WithDbAsync(async db =>
            (await db.DollTokens.SingleAsync(t => t.Token == tokens[0])).StatusAt(DateTime.UtcNow));
        status.Should().Be(DollTokenStatus.Available);
    }

    [Fact]
    public async Task Claim_Parallel_NoServerError()
    {
        var (_, tokens) = await SeedDollAsync(count: 1);
        var (client, _) = await RegisteredClientAsync();

        var results = await Task.WhenAll(Claim(client, tokens[0]), Claim(client, tokens[0]));

        results.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK);
        var owned = new List<bool>();
        foreach (var r in results) owned.Add((await Json(r)).GetProperty("alreadyOwned").GetBoolean());
        owned.Count(o => !o).Should().Be(1, "đúng một request thực sự mở khoá");
    }

    [Fact]
    public async Task SetActive_NotOwned_Returns403()
    {
        var (productId, _) = await SeedDollAsync(count: 1);
        var (client, _) = await RegisteredClientAsync();

        var res = await client.PutAsJsonAsync("/api/v1/me/active-doll", new { productId });

        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ErrorCode(res)).Should().Be("DOLL_NOT_OWNED");
    }

    [Fact]
    public async Task SetActive_Owned_Returns204()
    {
        var (firstDoll, firstTokens) = await SeedDollAsync(count: 1);
        var (_, secondTokens) = await SeedDollAsync(count: 1);
        var (client, _) = await RegisteredClientAsync();
        (await Claim(client, firstTokens[0])).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Claim(client, secondTokens[0])).StatusCode.Should().Be(HttpStatusCode.OK);

        var res = await client.PutAsJsonAsync("/api/v1/me/active-doll", new { productId = firstDoll });

        res.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var mine = await Json(await client.GetAsync("/api/v1/me/dolls"));
        mine.GetProperty("activeDollId").GetGuid().Should().Be(firstDoll);
        mine.GetProperty("dolls").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task OldEndpoint_IsGone()
    {
        var (client, _) = await RegisteredClientAsync();

        var res = await client.PostAsJsonAsync("/api/v1/gamification/claim-doll", new { dollToken = "VID-X" });

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>V27 §7: 10 lần mã sai ⇒ lần 11 (kể cả mã đúng) bị chặn 429.
    /// Hai lớp rate-limit cùng phát huy tác dụng: (1) custom IP 10/giờ trong <c>DollOwnershipService</c>
    /// trả <c>CLAIM_TEMPORARILY_BLOCKED</c>; (2) ASP.NET Core global limiter 10/phút trả <c>RATE_LIMIT_EXCEEDED</c>.
    /// Test chấp nhận cả hai — miễn status 429 và mã chưa bị claim.</summary>
    [Fact]
    public async Task Claim_BruteForce_Blocked()
    {
        var (productId, tokens) = await SeedDollAsync(count: 1);
        var (client, _) = await RegisteredClientAsync();

        for (var i = 0; i < 10; i++)
        {
            var bad = await Claim(client, "VID-AAAA-BBBB-CCCC-DDDD-EEEE-FFFF");
            bad.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await ErrorCode(bad)).Should().Be("TOKEN_INVALID");
        }

        var blocked = await Claim(client, tokens[0]);
        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        var code = await ErrorCode(blocked);
        code.Should().BeOneOf("CLAIM_TEMPORARILY_BLOCKED", "RATE_LIMIT_EXCEEDED");

        var stillUnclaimed = await _factory.WithDbAsync(db =>
            db.DollTokens.Where(t => t.Token == tokens[0]).Select(t => t.UserId).SingleAsync());
        stillUnclaimed.Should().BeNull();
    }
}
