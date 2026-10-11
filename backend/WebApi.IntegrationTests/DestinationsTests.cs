using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebApi.IntegrationTests;

/// <summary>V3-10: API công khai điểm đến theo tỉnh + API ảnh admin (kho R2 giả).</summary>
[Collection("api")]
public class DestinationsTests
{
    private readonly ViTaleApiFactory _factory;
    private readonly FakeStorage _fake = new();
    private readonly WebApplicationFactory<Program> _host;

    public DestinationsTests(ViTaleApiFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IStorageService>();
            s.AddSingleton<IStorageService>(_fake);
        }));
    }

    private static string NewProvinceCode() =>
        new(Enumerable.Range(0, 5).Select(_ => (char)('A' + Random.Shared.Next(26))).ToArray());

    /// <summary>Tạo tỉnh + 1 điểm published (chỉ có bản EN cho summary) + 1 điểm chưa published.</summary>
    private async Task<(string Code, Guid PublishedId)> SeedAsync()
    {
        var code = NewProvinceCode();
        var id = await _factory.WithDbAsync(async db =>
        {
            var region = Region.Create($"Tỉnh {code}", $"tinh-{code.ToLowerInvariant()}");
            region.Update(null, null, null, null, null, code);
            db.Regions.Add(region);

            var pub = Checkpoint.Create("Old Quarter", 21.03m, 105.85m, 400, region.Name, regionId: region.Id,
                nameVi: "Phố cổ", placeType: PlaceType.Complex, summaryEn: "Thirty-six streets",
                storyEn: "Story EN", storyVi: "Chuyện VI", sortOrder: 1);
            pub.Images.Add(CheckpointImage.Create(pub.Id, $"destinations/{pub.Id}/a.jpg", 1200, 800,
                "Ảnh: ViTale", "CC BY 4.0", thumbR2Key: $"destinations/{pub.Id}/a-480.jpg", altEn: "Street"));
            pub.Publish(code);

            var draft = Checkpoint.Create("Draft", 21.04m, 105.86m, 150, region.Name, regionId: region.Id);
            db.Checkpoints.AddRange(pub, draft);
            await db.SaveChangesAsync();
            return pub.Id;
        });
        return (code, id);
    }

    [Fact]
    public async Task Provinces_CountsOnlyPublished_WithCacheHeader()
    {
        var (code, publishedId) = await SeedAsync();
        var res = await _host.CreateClient().GetAsync("/api/v1/destinations/provinces?lang=vi");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Headers.CacheControl!.ToString().Should().Be("public, max-age=300");
        var list = await res.Content.ReadFromJsonAsync<JsonElement>();
        var mine = list.EnumerateArray().Single(p => p.GetProperty("provinceCode").GetString() == code);
        mine.GetProperty("destinationCount").GetInt32().Should().Be(1);
        mine.GetProperty("coverThumbUrl").GetString().Should().EndWith("a-480.jpg");
        // V3-12: ghim cho bản đồ toàn quốc — chỉ điểm đã công khai.
        var pin = mine.GetProperty("pins").EnumerateArray().Single();
        pin.GetProperty("id").GetGuid().Should().Be(publishedId); pin.GetProperty("name").GetString().Should().Be("Phố cổ");
        pin.GetProperty("latitude").GetDecimal().Should().BeInRange(8, 24);
    }

    [Fact]
    public async Task Province_Unknown_Returns404()
    {
        var res = await _host.CreateClient().GetAsync("/api/v1/destinations/provinces/XQXQX");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Province_Vi_FallsBackToEn_WhenViMissing()
    {
        var (code, id) = await SeedAsync();
        var res = await _host.CreateClient().GetAsync($"/api/v1/destinations/provinces/{code}?lang=vi");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        var d = body.GetProperty("destinations").EnumerateArray().Single();
        d.GetProperty("id").GetGuid().Should().Be(id);
        d.GetProperty("name").GetString().Should().Be("Phố cổ");
        d.GetProperty("summary").GetString().Should().Be("Thirty-six streets"); // thiếu VI ⇒ EN
        d.GetProperty("story").GetString().Should().Be("Chuyện VI");
        d.GetProperty("placeType").GetString().Should().Be("complex");
        d.GetProperty("radiusMeters").GetInt32().Should().Be(400);
        var img = d.GetProperty("images").EnumerateArray().Single();
        img.GetProperty("url").GetString().Should().Be($"https://cdn.test/destinations/{id}/a.jpg");
        img.GetProperty("credit").GetString().Should().Be("Ảnh: ViTale");
    }

    [Fact]
    public async Task AdminRole_CannotUseImageApi()
    {
        var (_, id) = await SeedAsync();
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, _host, StaffRole.Admin);
        var res = await client.PostAsJsonAsync($"/api/v1/admin/checkpoints/{id}/images/upload-url",
            new { contentType = "image/jpeg", sizeBytes = 1000 });
        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Manager_UploadsVerifiedImage_RejectsNonImage()
    {
        var (_, id) = await SeedAsync();
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, _host, StaffRole.Manager);

        var tooBig = await client.PostAsJsonAsync($"/api/v1/admin/checkpoints/{id}/images/upload-url",
            new { contentType = "image/png", sizeBytes = 9_000_000 });
        tooBig.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var urlRes = await client.PostAsJsonAsync($"/api/v1/admin/checkpoints/{id}/images/upload-url",
            new { contentType = "image/png", sizeBytes = 1000 });
        urlRes.StatusCode.Should().Be(HttpStatusCode.OK, await urlRes.Content.ReadAsStringAsync());
        var key = (await urlRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("key").GetString()!;
        key.Should().StartWith($"destinations/{id}/");

        // File giả mạo (không phải ảnh) ⇒ bị xoá + IMAGE_INVALID.
        _fake.Put(key, "not an image at all"u8.ToArray());
        var bad = await client.PostAsJsonAsync($"/api/v1/admin/checkpoints/{id}/images",
            new { key, width = 10, height = 10, credit = "c", license = "l" });
        bad.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        _fake.Contains(key).Should().BeFalse();

        _fake.Put(key, new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 });
        var ok = await client.PostAsJsonAsync($"/api/v1/admin/checkpoints/{id}/images",
            new { key, width = 640, height = 480, credit = "Ảnh: ViTale", license = "CC BY 4.0" });
        ok.StatusCode.Should().Be(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync());

        var count = await _factory.WithDbAsync(db => db.Set<CheckpointImage>().CountAsync(i => i.CheckpointId == id));
        count.Should().Be(2);
    }

    [Fact]
    public async Task Manager_CreateWithoutRadius_UsesPlaceTypeDefault()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, _host, StaffRole.Manager);
        var res = await client.PostAsJsonAsync("/api/v1/admin/checkpoints",
            new { name = "Cao nguyên đá", latitude = 23.2m, longitude = 105.3m, region = "Hà Giang", placeType = "vast" });
        res.StatusCode.Should().Be(HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("radius").GetInt32().Should().Be(3000);
    }

    [Fact]
    public async Task PublishReady_PublishesCompleteDrafts_SkipsIncomplete()
    {
        var code = NewProvinceCode();
        var (ready, missing) = await _factory.WithDbAsync(async db =>
        {
            var region = Region.Create($"Tỉnh {code}", $"tinh-{code.ToLowerInvariant()}");
            region.Update(null, null, null, null, null, code);
            db.Regions.Add(region);
            var ok = Checkpoint.Create("Ready", 21.03m, 105.85m, 300, region.Name, regionId: region.Id,
                storyEn: "Story EN", storyVi: "Chuyện VI");
            ok.Images.Add(CheckpointImage.Create(ok.Id, $"destinations/{ok.Id}/a.jpg", 1200, 800, "Ảnh: ViTale", "CC BY 4.0"));
            var noImage = Checkpoint.Create("No image", 21.04m, 105.86m, 300, region.Name, regionId: region.Id,
                storyEn: "Story EN", storyVi: "Chuyện VI");
            db.Checkpoints.AddRange(ok, noImage);
            await db.SaveChangesAsync();
            return (ok.Id, noImage.Id);
        });

        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, _host, StaffRole.Manager);
        var res = await client.PostAsync("/api/v1/admin/checkpoints/publish-ready", null);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("published").GetInt32().Should().BeGreaterThanOrEqualTo(1);

        var states = await _factory.WithDbAsync(db => db.Checkpoints.AsNoTracking()
            .Where(c => c.Id == ready || c.Id == missing).ToDictionaryAsync(c => c.Id, c => c.IsPublished));
        states[ready].Should().BeTrue();
        states[missing].Should().BeFalse();
    }
}
