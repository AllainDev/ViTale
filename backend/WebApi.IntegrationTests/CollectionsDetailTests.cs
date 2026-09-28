using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace WebApi.IntegrationTests;

/// <summary>D10 — trang Búp bê: danh sách có slug, chi tiết theo slug.</summary>
[Collection("api")]
public class CollectionsDetailTests
{
    private readonly ViTaleApiFactory _factory;
    public CollectionsDetailTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task List_ContainsNangTam_WithSlugAndHighlight()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/collections");
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await res.Content.ReadFromJsonAsync<JsonElement>();
        var nangTam = items.EnumerateArray()
            .Single(i => i.TryGetProperty("slug", out var s) && s.GetString() == "nang-tam");

        nangTam.GetProperty("isHighlight").GetBoolean().Should().BeTrue();
        nangTam.GetProperty("productType").GetString().Should().Be("Doll");
        nangTam.GetProperty("image").GetString().Should().EndWith("nang-tam-trong-hop.webp");
        nangTam.GetProperty("secondaryImage").GetString().Should().EndWith("nang-tam-non-quai-thao.webp");
        // Trường cũ vẫn phải còn (frontend/e2e cũ dùng)
        nangTam.TryGetProperty("title", out _).Should().BeTrue();
        nangTam.TryGetProperty("vietnameseTitle", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Detail_ReturnsNangTam_WithFiveOrderedImages()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/collections/nang-tam");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Headers.CacheControl?.Public.Should().BeTrue();

        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("name").GetString().Should().Be("Nàng Tấm");
        body.GetProperty("stampText").GetString().Should().Be("QUAN HỌ");
        body.GetProperty("price").ValueKind.Should().Be(JsonValueKind.Null);

        var images = body.GetProperty("images").EnumerateArray().ToList();
        images.Should().HaveCount(5);
        images[0].GetProperty("url").GetString().Should().EndWith("nang-tam-trong-hop.webp");
        images.Should().OnlyContain(i => !string.IsNullOrEmpty(i.GetProperty("altEn").GetString())
                                      && !string.IsNullOrEmpty(i.GetProperty("altVi").GetString()));

        body.GetProperty("accessories").GetArrayLength().Should().BeGreaterThan(0);
        body.GetProperty("outfitEn").GetArrayLength().Should().Be(5);
    }

    [Fact]
    public async Task Detail_UnknownSlug_Returns404()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/collections/khong-ton-tai");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("NANG-TAM")]
    [InlineData("nang%20tam")]
    [InlineData("nang--tam")]
    public async Task Detail_InvalidSlug_Returns400(string slug)
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync($"/api/v1/collections/{slug}");
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
