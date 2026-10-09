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
}
