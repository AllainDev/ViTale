using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V3-13: gamification/status trả memberSince (ngày cấp hộ chiếu) và firstChatAt (tem "Gặp Nàng Tấm").</summary>
[Collection("api")]
public class GamificationStatusTests
{
    private readonly ViTaleApiFactory _factory;
    public GamificationStatusTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Status_HasMemberSince_AndFirstChatAt_AfterFirstChat()
    {
        _ = _factory.CreateClient();
        Guid travelerId;
        string jwt;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
            var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
            var email = $"itest-status-{Guid.NewGuid():N}@example.com";
            var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Status Test");
            account.MarkEmailVerified();
            db.PassportAccounts.Add(account);
            var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
            traveler.LinkAccount(account.Id);
            db.Travelers.Add(traveler);
            await db.SaveChangesAsync();
            travelerId = traveler.Id;
            jwt = auth.GenerateJwt(traveler.Id, email, true);
        }

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

        var res = await client.GetAsync("/api/v1/gamification/status");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("memberSince").GetDateTime().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(5));
        body.GetProperty("firstChatAt").ValueKind.Should().Be(JsonValueKind.Null);

        await _factory.WithDbAsync(async db =>
        {
            var session = ChatSession.Create(travelerId);
            session.IncrementTurnCount();
            db.ChatSessions.Add(session);
            await db.SaveChangesAsync();
            return 0;
        });

        body = await (await client.GetAsync("/api/v1/gamification/status")).Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("firstChatAt").ValueKind.Should().Be(JsonValueKind.String);
    }

    [Fact]
    public async Task AllCheckpoints_HasProvinceCode_FromRegion_OrLegacyText()
    {
        _ = _factory.CreateClient();
        string jwt;
        Guid withRegion, legacy;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
            var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
            var region = Region.Create($"Tỉnh test {Guid.NewGuid():N}", $"itest-{Guid.NewGuid():N}");
            region.Update(null, null, null, null, null, provinceCode: "QT");
            db.Regions.Add(region);
            var a = Checkpoint.Create("Itest region pin", 16.8m, 107.1m, 150, region.Name, regionId: region.Id);
            var b = Checkpoint.Create("Itest legacy pin", 21.03m, 105.85m, 120, "Hà Nội");
            db.Checkpoints.AddRange(a, b);
            var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
            db.Travelers.Add(traveler);
            await db.SaveChangesAsync();
            (withRegion, legacy) = (a.Id, b.Id);
            jwt = auth.GenerateJwt(traveler.Id, null, false);
        }

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        var body = await (await client.GetAsync("/api/v1/gamification/all-checkpoints")).Content.ReadFromJsonAsync<JsonElement>();
        var list = body.GetProperty("checkpoints").EnumerateArray().ToList();
        JsonElement Find(Guid id) => list.Single(c => c.GetProperty("id").GetGuid() == id);
        Find(withRegion).GetProperty("provinceCode").GetString().Should().Be("QT");
        Find(legacy).GetProperty("provinceCode").GetString().Should().Be("HN");
        Find(legacy).GetProperty("radiusMeters").GetInt32().Should().Be(120);
    }
}
