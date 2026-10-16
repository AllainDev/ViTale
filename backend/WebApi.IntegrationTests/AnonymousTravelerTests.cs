using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;

namespace WebApi.IntegrationTests;

/// <summary>
/// V4-06 (S3): traveler ẩn danh chỉ được tạo khi endpoint thật sự cần (trước đây middleware tạo cho MỌI request
/// không cookie, kể cả 404 / 429) + job dọn traveler ẩn danh rỗng quá 30 ngày.
/// </summary>
[Collection("api")]
public class AnonymousTravelerTests
{
    private const string SessionCookie = "vitale_session";
    private readonly ViTaleApiFactory _factory;
    public AnonymousTravelerTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>Không tự giữ cookie ⇒ mỗi request gửi đúng cookie test muốn.</summary>
    private HttpClient NoCookieClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });

    private Task<int> TravelerCountAsync() => _factory.WithDbAsync(db => db.Travelers.CountAsync());

    private static string? SessionFrom(HttpResponseMessage res) =>
        res.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.FirstOrDefault(c => c.StartsWith(SessionCookie + "="))?.Split(';')[0]
            : null;

    [Fact]
    public async Task Collections_WithoutCookie_CreatesNoTraveler_NoCookie_PublicCache()
    {
        var client = NoCookieClient();
        var before = await TravelerCountAsync();

        for (var i = 0; i < 2; i++)
        {
            var res = await client.GetAsync("/api/v1/collections");
            res.StatusCode.Should().Be(HttpStatusCode.OK);
            SessionFrom(res).Should().BeNull();
            res.Headers.CacheControl!.Public.Should().BeTrue();
        }

        (await TravelerCountAsync()).Should().Be(before);
    }

    [Fact]
    public async Task UnknownPath_WithoutCookie_CreatesNoTraveler()
    {
        var before = await TravelerCountAsync();

        var res = await NoCookieClient().GetAsync("/api/v1/khong-ton-tai");

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        SessionFrom(res).Should().BeNull();
        (await TravelerCountAsync()).Should().Be(before);
    }

    [Fact]
    public async Task Profile_WithoutCookie_ReturnsGuest_CreatesNoTraveler()
    {
        var before = await TravelerCountAsync();

        var res = await NoCookieClient().GetAsync("/api/v1/auth/profile");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isRegistered").GetBoolean().Should().BeFalse();
        SessionFrom(res).Should().BeNull("trang nào cũng gọi /auth/profile — không được sinh traveler cho người chỉ xem");
        (await TravelerCountAsync()).Should().Be(before);
    }

    [Fact]
    public async Task GamificationStatus_WithoutCookie_CreatesOneTraveler_ThenReusesIt()
    {
        var client = NoCookieClient();
        var before = await TravelerCountAsync();

        var first = await client.GetAsync("/api/v1/gamification/status");
        first.StatusCode.Should().Be(HttpStatusCode.OK, await first.Content.ReadAsStringAsync());
        var session = SessionFrom(first);
        session.Should().NotBeNull();
        (await TravelerCountAsync()).Should().Be(before + 1);

        var again = new HttpRequestMessage(HttpMethod.Get, "/api/v1/gamification/status");
        again.Headers.Add("Cookie", session);
        (await client.SendAsync(again)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await TravelerCountAsync()).Should().Be(before + 1);
    }

    [Fact]
    public async Task AnonymousCheckin_StillWorks()
    {
        var lat = 10.10m + Random.Shared.Next(0, 900) / 10000m;
        const decimal lng = 106.90m;
        var code = new string(Enumerable.Range(0, 5).Select(_ => (char)('A' + Random.Shared.Next(26))).ToArray());
        var checkpointId = await _factory.WithDbAsync(async db =>
        {
            var region = Region.Create($"Tỉnh {code}", $"tinh-{code.ToLowerInvariant()}");
            region.Update(null, null, null, null, null, code);
            db.Regions.Add(region);
            var cp = Checkpoint.Create("Anon Spot", lat, lng, 200, region.Name, regionId: region.Id,
                nameVi: "Điểm ẩn danh", placeType: PlaceType.Spot, summaryEn: "Spot", storyEn: "Story", storyVi: "Chuyện");
            cp.Images.Add(CheckpointImage.Create(cp.Id, $"destinations/{cp.Id}/a.jpg", 1200, 800, "Ảnh: ViTale", "CC BY 4.0"));
            cp.Publish(code);
            db.Checkpoints.Add(cp);
            await db.SaveChangesAsync();
            return cp.Id;
        });

        var res = await NoCookieClient().PostAsJsonAsync("/api/v1/gamification/checkin",
            new { latitude = lat, longitude = lng, accuracyMeters = 10, checkpointId });

        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        SessionFrom(res).Should().NotBeNull("khách ẩn danh check-in lần đầu ⇒ được cấp phiên");
    }

    [Fact]
    public async Task Register_FromAnonymousSession_LinksThatTraveler()
    {
        var client = NoCookieClient();
        var session = SessionFrom(await client.GetAsync("/api/v1/gamification/status"))!;
        var travelerId = Guid.Parse(session.Split('=')[1]);
        var email = $"itest-anon-{Guid.NewGuid():N}@example.com";

        var register = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/register")
        {
            Content = JsonContent.Create(new { email, password = "IntegrationTest123!", fullName = "Anon Register" }),
        };
        register.Headers.Add("Cookie", session);
        (await client.SendAsync(register)).StatusCode.Should().Be(HttpStatusCode.OK);

        var linked = await _factory.WithDbAsync(async db => new
        {
            Traveler = await db.Travelers.AsNoTracking().SingleAsync(t => t.Id == travelerId),
            AccountId = await db.PassportAccounts.Where(a => a.Email == email).Select(a => a.Id).SingleAsync(),
        });
        linked.Traveler.LinkedAccountId.Should().Be(linked.AccountId);
    }

    [Fact]
    public async Task ExpiredJwtCookie_WithoutSession_Is401_CreatesNoTraveler()
    {
        // JWT hết hạn phải ra 401 để FE tự gọi /auth/refresh — không được biến thành khách ẩn danh mới.
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-jwt-secret-at-least-32-chars"));
        var expired = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: "vitale.vn", audience: "app.vitale.vn",
            claims: [new Claim("tid", Guid.NewGuid().ToString())],
            notBefore: DateTime.UtcNow.AddHours(-2), expires: DateTime.UtcNow.AddHours(-1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
        var before = await TravelerCountAsync();

        var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/gamification/status");
        req.Headers.Add("Cookie", $"vitale_jwt={expired}");
        var res = await NoCookieClient().SendAsync(req);

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        SessionFrom(res).Should().BeNull();
        (await TravelerCountAsync()).Should().Be(before);
    }

    [Fact]
    public async Task Cleanup_DeletesOnlyOldEmptyAnonymousTravelers()
    {
        var ids = await _factory.WithDbAsync(async db =>
        {
            Traveler New() { var t = Traveler.CreateAnonymous($"cleanup-{Guid.NewGuid():N}"[..20]); db.Travelers.Add(t); return t; }
            var emptyOld = New();
            var withCheckin = New();
            var withDailyUsage = New();
            var young = New();
            var linked = New();
            var account = PassportAccount.CreateWithEmailPassword($"itest-cleanup-{Guid.NewGuid():N}@example.com", "x", "Cleanup");
            db.PassportAccounts.Add(account);
            linked.LinkAccount(account.Id);
            await db.SaveChangesAsync();
            return (emptyOld: emptyOld.Id, withCheckin: withCheckin.Id, withDailyUsage: withDailyUsage.Id, young: young.Id, linked: linked.Id);
        });

        await _factory.WithDbAsync(async db =>
        {
            // Bảng có FK (checkin_records) và bảng KHÔNG có FK (chat_daily_usage) đều phải giữ traveler lại.
            var checkpointId = await db.Checkpoints.Select(c => c.Id).FirstOrDefaultAsync();
            if (checkpointId == Guid.Empty)
            {
                var cp = Checkpoint.Create("Cleanup Spot", 10.5m, 106.5m, 100, "Region");
                db.Checkpoints.Add(cp);
                await db.SaveChangesAsync();
                checkpointId = cp.Id;
            }
            db.CheckinRecords.Add(CheckinRecord.Create(ids.withCheckin, checkpointId, DateTime.UtcNow.AddDays(-31), Guid.NewGuid()));
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO chat_daily_usage (traveler_id, day, questions, tokens) VALUES ({ids.withDailyUsage}, {DateOnly.FromDateTime(DateTime.UtcNow)}, 1, 100)");
            Guid[] old = [ids.emptyOld, ids.withCheckin, ids.withDailyUsage, ids.linked];
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE travelers SET created_at = now() - interval '31 days' WHERE id = ANY({old})");
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE travelers SET created_at = now() - interval '10 days' WHERE id = {ids.young}");
            return 0;
        });

        await new MaintenanceCleanupService(_factory.Services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<MaintenanceCleanupService>.Instance).RunOnceAsync(default);

        var left = await _factory.WithDbAsync(db => db.Travelers
            .Where(t => new[] { ids.emptyOld, ids.withCheckin, ids.withDailyUsage, ids.young, ids.linked }.Contains(t.Id))
            .Select(t => t.Id).ToListAsync());
        left.Should().NotContain(ids.emptyOld, "ẩn danh, 31 ngày, không có dữ liệu ⇒ xoá");
        left.Should().Contain([ids.withCheckin, ids.withDailyUsage, ids.young, ids.linked]);
    }
}
