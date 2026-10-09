using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V3-23: check-in GPS tại một điểm đến đã published ⇒ hộ chiếu có dấu (FE tính thành tựu "Dấu đầu tiên" từ stamps).</summary>
[Collection("api")]
public class CheckinStampFlowTests
{
    private readonly ViTaleApiFactory _factory;
    public CheckinStampFlowTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CheckinAtDestination_AddsStamp_SecondTimeIs409_FarAwayIs404()
    {
        // Toạ độ riêng (Cà Mau) để không trùng điểm của test khác trong cùng DB.
        var lat = 9.10m + Random.Shared.Next(0, 900) / 10000m;
        const decimal lng = 105.10m;
        var code = new string(Enumerable.Range(0, 5).Select(_ => (char)('A' + Random.Shared.Next(26))).ToArray());
        var checkpointId = await _factory.WithDbAsync(async db =>
        {
            var region = Region.Create($"Tỉnh {code}", $"tinh-{code.ToLowerInvariant()}");
            region.Update(null, null, null, null, null, code);
            db.Regions.Add(region);
            var cp = Checkpoint.Create("Mui Ca Mau", lat, lng, 200, region.Name, regionId: region.Id,
                nameVi: "Mũi Cà Mau", placeType: PlaceType.Spot, summaryEn: "Southern tip", storyEn: "Story", storyVi: "Chuyện");
            cp.Images.Add(CheckpointImage.Create(cp.Id, $"destinations/{cp.Id}/a.jpg", 1200, 800, "Ảnh: ViTale", "CC BY 4.0"));
            cp.Publish(code);
            db.Checkpoints.Add(cp);
            await db.SaveChangesAsync();
            return cp.Id;
        });

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateTraveler());

        var before = await client.GetFromJsonAsync<JsonElement>("/api/v1/gamification/status");
        before.GetProperty("stamps").GetArrayLength().Should().Be(0);

        var far = await client.PostAsJsonAsync("/api/v1/gamification/checkin",
            new { latitude = lat + 0.05m, longitude = lng, accuracyMeters = 10, checkpointId });
        far.StatusCode.Should().Be(HttpStatusCode.NotFound); // OUT_OF_RANGE

        var ok = await client.PostAsJsonAsync("/api/v1/gamification/checkin",
            new { latitude = lat, longitude = lng, accuracyMeters = 10, checkpointId });
        ok.StatusCode.Should().Be(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync());

        var after = await client.GetFromJsonAsync<JsonElement>("/api/v1/gamification/status");
        after.GetProperty("stamps").EnumerateArray()
            .Should().ContainSingle(s => s.GetProperty("checkpointId").GetGuid() == checkpointId);

        var again = await client.PostAsJsonAsync("/api/v1/gamification/checkin",
            new { latitude = lat, longitude = lng, accuracyMeters = 10, checkpointId });
        again.StatusCode.Should().Be(HttpStatusCode.Conflict); // ALREADY_COMPLETED
    }

    private string CreateTraveler()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var email = $"itest-checkin-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Checkin Test");
        account.MarkEmailVerified();
        db.PassportAccounts.Add(account);
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.Travelers.Add(traveler);
        db.SaveChanges();
        return auth.GenerateJwt(traveler.Id, email, true);
    }
}
