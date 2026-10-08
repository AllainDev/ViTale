using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebApi.IntegrationTests;

/// <summary>V3-11 nhập điểm đến từ JSON + V3-18 đồng bộ 34 tỉnh, xem chi tiết, sửa tọa độ.</summary>
[Collection("api")]
public class DestinationImportTests
{
    private readonly ViTaleApiFactory _factory;
    private readonly FakeStorage _storage = new();
    private readonly WebApplicationFactory<Program> _host;

    public DestinationImportTests(ViTaleApiFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IStorageService>();
            s.AddSingleton<IStorageService>(_storage);
            s.AddHttpClient<WebApi.Services.CommonsImageClient>()
             .ConfigurePrimaryHttpMessageHandler(() => new FakeCommonsHandler());
        }));
    }

    private static object Item(string slug) => new
    {
        provinceCode = "HUE", slug, placeType = "complex", nameVi = "Đại Nội thử", nameEn = "Imperial City test",
        latitude = 16.4697m, longitude = 107.5778m, radiusMeters = (int?)null,
        summaryVi = "Tóm tắt", summaryEn = "Summary", storyVi = "Câu chuyện", storyEn = "Story",
        sources = new[] { "https://en.wikipedia.org/wiki/Imperial_City_of_Hu%E1%BA%BF" },
        images = new object[]
        {
            new { altVi = "Ngọ Môn", altEn = "Meridian Gate", credit = "A", license = "CC BY 4.0",
                  sourceUrl = "https://commons.wikimedia.org/wiki/File:Meridian_Gate.jpg" },
            new { altVi = "x", altEn = "x", credit = "B", license = "Unsplash License",
                  sourceUrl = "https://unsplash.com/photos/abc" },
        },
    };

    [Fact]
    public async Task Import_CreatesUnpublishedWithCommonsImage_SecondRunSkips()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, _host, StaffRole.Manager);
        var slug = $"dai-noi-{Guid.NewGuid():N}"[..20];

        var first = await (await client.PostAsJsonAsync("/api/v1/admin/checkpoints/import", new[] { Item(slug) }))
            .Content.ReadFromJsonAsync<JsonElement>();
        first.GetProperty("created").EnumerateArray().Select(e => e.GetString()).Should().Equal(slug);
        first.GetProperty("errors").GetArrayLength().Should().Be(1, "ảnh Unsplash phải upload tay");

        var second = await (await client.PostAsJsonAsync("/api/v1/admin/checkpoints/import", new[] { Item(slug) }))
            .Content.ReadFromJsonAsync<JsonElement>();
        second.GetProperty("skipped").EnumerateArray().Select(e => e.GetString()).Should().Equal(slug);
        second.GetProperty("created").GetArrayLength().Should().Be(0);

        var (count, published, placeType, radius, code, images) = await _factory.WithDbAsync(async db =>
        {
            var c = await db.Checkpoints.Include(x => x.Images).Include(x => x.RegionEntity).SingleAsync(x => x.Slug == slug);
            return (await db.Checkpoints.CountAsync(x => x.Slug == slug), c.IsPublished, c.PlaceType, c.Radius,
                c.RegionEntity!.ProvinceCode, c.Images.ToList());
        });
        count.Should().Be(1);
        published.Should().BeFalse();
        placeType.Should().Be(PlaceType.Complex);
        radius.Should().Be(400);
        code.Should().Be("HUE");
        images.Should().ContainSingle();
        images[0].Width.Should().Be(1600);
        _storage.Contains(images[0].R2Key).Should().BeTrue();
        _storage.Contains(images[0].ThumbR2Key!).Should().BeTrue();
    }

    [Fact]
    public async Task SyncProvinces_Idempotent_34ProvinceRegions()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, _host, StaffRole.Manager);
        (await client.PostAsync("/api/v1/admin/regions/sync-provinces", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        var again = await (await client.PostAsync("/api/v1/admin/regions/sync-provinces", null)).Content.ReadFromJsonAsync<JsonElement>();
        again.GetProperty("created").GetInt32().Should().Be(0);

        var codes = Provinces.All.Select(p => p.Code).ToList();
        var perCode = await _factory.WithDbAsync(db => db.Regions.Where(r => codes.Contains(r.ProvinceCode!))
            .GroupBy(r => r.ProvinceCode).Select(g => g.Count()).ToListAsync());
        perCode.Should().HaveCount(34).And.OnlyContain(n => n == 1);
    }

    [Fact]
    public async Task Detail_ReturnsImages_AndPatchUpdatesCoordinates()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, _host, StaffRole.Manager);
        var slug = $"coords-{Guid.NewGuid():N}"[..20];
        await client.PostAsJsonAsync("/api/v1/admin/checkpoints/import", new[] { Item(slug) });
        var id = await _factory.WithDbAsync(db => db.Checkpoints.Where(x => x.Slug == slug).Select(x => x.Id).SingleAsync());

        var detail = await (await client.GetAsync($"/api/v1/admin/checkpoints/{id}")).Content.ReadFromJsonAsync<JsonElement>();
        detail.GetProperty("images")[0].GetProperty("url").GetString().Should().StartWith("https://cdn.test/destinations/");
        detail.GetProperty("provinceCode").GetString().Should().Be("HUE");

        (await client.PatchAsJsonAsync($"/api/v1/admin/checkpoints/{id}", new { latitude = 16.4675m }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PatchAsJsonAsync($"/api/v1/admin/checkpoints/{id}", new { latitude = 16.4675m, longitude = 107.5792m }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        var lat = await _factory.WithDbAsync(db => db.Checkpoints.Where(x => x.Id == id).Select(x => x.Latitude).SingleAsync());
        lat.Should().Be(16.4675m);
    }

    /// <summary>Giả Commons: api.php trả thumburl 1600×1067; tải ảnh trả byte JPEG.</summary>
    private sealed class FakeCommonsHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/api.php"))
            {
                var w = request.RequestUri.Query.Contains("iiurlwidth=480") ? 480 : 1600;
                var json = JsonSerializer.Serialize(new { query = new { pages = new Dictionary<string, object>
                {
                    ["1"] = new { imageinfo = new[] { new { thumburl = $"https://upload.test/{w}.jpg", thumbwidth = w, thumbheight = w * 2 / 3 } } },
                } } });
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
            }
            var jpeg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1 };
            var content = new ByteArrayContent(jpeg);
            content.Headers.ContentType = new("image/jpeg");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}
