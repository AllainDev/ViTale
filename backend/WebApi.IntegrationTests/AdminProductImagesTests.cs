using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>P03 — admin có thể thêm/xoá/sắp xếp ảnh sản phẩm và chỉnh slug với kiểm tra trùng.
/// Đặt trong collection "api" để share factory (và rate-limit window) với các test khác.
/// Đăng nhập admin 1 lần qua static lazy, tránh rate-limit /admin/login = 5/60s.
/// (P03a cũng test product.modelId liên kết với Character.)</summary>
[Collection("api")]
public class AdminProductImagesTests
{
    private readonly ViTaleApiFactory _factory;
    public AdminProductImagesTests(ViTaleApiFactory factory) => _factory = factory;

    private const string AdminUsername = "admin-p03";
    private const string AdminPassword = "AdminP03Test123!";

    // Share JWT giữa các test instance trong cùng class — xUnit chạy sequential trong class.
    private static string? s_token;
    private static readonly SemaphoreSlim s_initLock = new(1, 1);

    private async Task<HttpClient> GetClientAsync()
    {
        await s_initLock.WaitAsync();
        try
        {
            if (s_token == null)
            {
                // Seed admin.
                await _factory.WithDbAsync(async db =>
                {
                    if (!await db.AdminUsers.AnyAsync(a => a.Username == AdminUsername))
                    {
                        db.AdminUsers.Add(AdminUser.Create(AdminUsername, AdminUsername, null, Domain.Enums.StaffRole.Admin,
                            BCrypt.Net.BCrypt.HashPassword(AdminPassword, 4), mustChangePassword: false));
                        return await db.SaveChangesAsync();
                    }
                    return 0;
                });

                // Login 1 lần.
                using var boot = _factory.CreateClient();
                var login = await boot.PostAsJsonAsync("/api/v1/admin/login", new { username = AdminUsername, password = AdminPassword });
                login.StatusCode.Should().Be(HttpStatusCode.OK, "admin phải đăng nhập được");
                var body = await login.Content.ReadFromJsonAsync<JsonElement>();
                s_token = body.GetProperty("token").GetString()!;
            }

            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", s_token);
            return client;
        }
        finally { s_initLock.Release(); }
    }

    /// <summary>Tạo Doll qua admin endpoint (đã có token).</summary>
    private async Task<Guid> CreateDollAsync(HttpClient client, string slug)
    {
        var req = new
        {
            name = "Test Doll",
            region = "Hà Nội",
            productType = "Doll",
            sku = (string?)null,
            slug,
            nameVi = (string?)null,
            subtitleEn = (string?)null,
            subtitleVi = (string?)null,
            description = (string?)null,
            descriptionVi = (string?)null,
            storyEn = (string?)null,
            storyVi = (string?)null,
            stampText = (string?)null,
            material = "Organic yarn",
            materialVi = "Len hữu cơ",
            careEn = (string?)null,
            careVi = (string?)null,
            heightCm = (decimal?)null,
            weightGrams = (int?)null,
            price = (string?)null,
            imageUrl = (string?)null,
            outfitEn = (object[]?)null,
            outfitVi = (object[]?)null,
            accessories = (object[]?)null,
            isHighlight = false
        };
        var res = await client.PostAsJsonAsync("/api/v1/admin/products", req);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    /// <summary>Tạo Doll bằng cách gieo trực tiếp vào DB — không cần auth.</summary>
    private async Task<Guid> SeedDollAsync(string slug, string name = "Seeded Doll")
    {
        return await _factory.WithDbAsync(async db =>
        {
            var product = Product.Create(name, "Hà Nội", ProductType.Doll);
            product.UpdateDetails(slug: slug, stampText: "QUAN HỘ");
            db.Products.Add(product);
            await db.SaveChangesAsync();
            return product.Id;
        });
    }

    [Fact]
    public async Task AddImage_Returns201_AndAppearsInGet()
    {
        var client = await GetClientAsync();
        var dollId = await CreateDollAsync(client, "add-img");

        var add = await client.PostAsJsonAsync($"/api/v1/admin/products/{dollId}/images", new
        {
            url = "/images/dolls/test-1.webp",
            altEn = "Front view",
            altVi = "Góc trước",
            captionEn = (string?)null,
            captionVi = (string?)null
        });
        add.StatusCode.Should().Be(HttpStatusCode.Created);

        var added = await add.Content.ReadFromJsonAsync<JsonElement>();
        added.GetProperty("url").GetString().Should().Be("/images/dolls/test-1.webp");
        added.GetProperty("sortOrder").GetInt32().Should().Be(0);

        var get = await client.GetAsync($"/api/v1/admin/products/{dollId}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);
        var detail = await get.Content.ReadFromJsonAsync<JsonElement>();
        var images = detail.GetProperty("images").EnumerateArray().ToList();
        images.Should().HaveCount(1);
        images[0].GetProperty("url").GetString().Should().EndWith("test-1.webp");
    }

    [Fact]
    public async Task AddImage_RejectsBadUrl_AndDeleteReorders()
    {
        var client = await GetClientAsync();
        var dollId = await CreateDollAsync(client, "bad-url");

        var bad = await client.PostAsJsonAsync($"/api/v1/admin/products/{dollId}/images", new
        {
            url = "ftp://nope.example.com/img.png",
            altEn = "x",
            altVi = "y"
        });
        bad.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Add 3 images
        var ids = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            var res = await client.PostAsJsonAsync($"/api/v1/admin/products/{dollId}/images", new
            {
                url = $"/images/dolls/reorder-{i}.webp",
                altEn = $"en-{i}",
                altVi = $"vi-{i}"
            });
            res.StatusCode.Should().Be(HttpStatusCode.Created);
            ids.Add((await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
        }

        // Đảo thứ tự: 3, 1, 2
        var put = await client.PutAsJsonAsync(
            $"/api/v1/admin/products/{dollId}/images/order",
            new { orderedIds = new[] { ids[2], ids[0], ids[1] } });
        put.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Xoá ảnh sort_order 0 (giờ là ids[2])
        var del = await client.DeleteAsync($"/api/v1/admin/products/{dollId}/images/{ids[2]}");
        del.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var get = await client.GetAsync($"/api/v1/admin/products/{dollId}");
        var detail = await get.Content.ReadFromJsonAsync<JsonElement>();
        var imgs = detail.GetProperty("images").EnumerateArray().ToList();
        imgs.Should().HaveCount(2);
        imgs[0].GetProperty("id").GetGuid().Should().Be(ids[0]);
        imgs[0].GetProperty("sortOrder").GetInt32().Should().Be(0);
        imgs[1].GetProperty("id").GetGuid().Should().Be(ids[1]);
        imgs[1].GetProperty("sortOrder").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task ReorderImages_RejectsWrongSet()
    {
        var client = await GetClientAsync();
        var dollId = await CreateDollAsync(client, "reorder-bad");

        var put = await client.PutAsJsonAsync(
            $"/api/v1/admin/products/{dollId}/images/order",
            new { orderedIds = new[] { Guid.NewGuid() } });
        put.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SlugUniqueness_CreateAndUpdate_Returns409()
    {
        var client = await GetClientAsync();

        await CreateDollAsync(client, "slug-conflict");
        var second = await CreateDollAsync(client, "slug-conflict-2");

        // POST với slug trùng → 409
        var conflictCreate = await client.PostAsJsonAsync("/api/v1/admin/products", new
        {
            name = "Conflict",
            region = "Hà Nội",
            productType = "Doll",
            sku = (string?)null,
            slug = "slug-conflict",
            nameVi = (string?)null,
            subtitleEn = (string?)null,
            subtitleVi = (string?)null,
            description = (string?)null,
            descriptionVi = (string?)null,
            storyEn = (string?)null,
            storyVi = (string?)null,
            stampText = (string?)null,
            material = (string?)null,
            materialVi = (string?)null,
            careEn = (string?)null,
            careVi = (string?)null,
            heightCm = (decimal?)null,
            weightGrams = (int?)null,
            price = (string?)null,
            imageUrl = (string?)null,
            outfitEn = (object[]?)null,
            outfitVi = (object[]?)null,
            accessories = (object[]?)null,
            isHighlight = false
        });
        conflictCreate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var cBody = await conflictCreate.Content.ReadFromJsonAsync<JsonElement>();
        cBody.GetProperty("message").GetString().Should().Be("Slug đã tồn tại");

        // PUT với slug trùng sản phẩm khác → 409
        var conflictUpdate = await client.PutAsJsonAsync($"/api/v1/admin/products/{second}", new
        {
            name = "Second",
            region = "Hà Nội",
            sku = (string?)null,
            slug = "slug-conflict",
            nameVi = (string?)null,
            subtitleEn = (string?)null,
            subtitleVi = (string?)null,
            description = (string?)null,
            descriptionVi = (string?)null,
            storyEn = (string?)null,
            storyVi = (string?)null,
            stampText = (string?)null,
            material = (string?)null,
            materialVi = (string?)null,
            careEn = (string?)null,
            careVi = (string?)null,
            heightCm = (decimal?)null,
            weightGrams = (int?)null,
            price = (string?)null,
            imageUrl = (string?)null,
            outfitEn = (object[]?)null,
            outfitVi = (object[]?)null,
            accessories = (object[]?)null,
            isHighlight = false
        });
        conflictUpdate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task UnauthRequests_Return401_AndUnknownProduct_404()
    {
        var dollId = await SeedDollAsync("auth-test");

        // Client mới không có token.
        using var anon = _factory.CreateClient();

        var get = await anon.GetAsync($"/api/v1/admin/products/{Guid.NewGuid()}");
        get.StatusCode.Should().Be(HttpStatusCode.Unauthorized, "GET không có token → 401 trước khi vào controller");

        var add = await anon.PostAsJsonAsync($"/api/v1/admin/products/{dollId}/images", new
        {
            url = "/images/x.webp",
            altEn = "x",
            altVi = "y"
        });
        add.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Có token nhưng id không tồn tại → 404
        var authedClient = await GetClientAsync();
        var get404 = await authedClient.GetAsync($"/api/v1/admin/products/{Guid.NewGuid()}");
        get404.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── P03a: Product.modelId → Character ───────────────────────────────

    /// <summary>Seed Character mới trong DB test (không qua endpoint) để test link model.</summary>
    private async Task<Guid> SeedCharacterAsync(string name = "Test Character", string modelUrl = "/models/test.glb")
    {
        return await _factory.WithDbAsync(async db =>
        {
            var c = Character.Create(name, "VN-HN", modelUrl, "{}", "test");
            db.Characters.Add(c);
            await db.SaveChangesAsync();
            return c.Id;
        });
    }

    [Fact]
    public async Task SetModel_LinkToCharacter_PersistsAndReturnsInGet()
    {
        var client = await GetClientAsync();
        var dollId = await CreateDollAsync(client, "model-link");
        var characterId = await SeedCharacterAsync("Nàng Tấm Test", "/models/nangtam-test.glb");

        var put = await client.PutAsJsonAsync($"/api/v1/admin/products/{dollId}", new
        {
            name = "Test Doll",
            region = "Hà Nội",
            sku = (string?)null,
            slug = "model-link",
            nameVi = (string?)null,
            subtitleEn = (string?)null,
            subtitleVi = (string?)null,
            description = (string?)null,
            descriptionVi = (string?)null,
            storyEn = (string?)null,
            storyVi = (string?)null,
            stampText = (string?)null,
            material = "Organic yarn",
            materialVi = (string?)null,
            careEn = (string?)null,
            careVi = (string?)null,
            heightCm = (decimal?)null,
            weightGrams = (int?)null,
            price = (string?)null,
            imageUrl = (string?)null,
            modelId = characterId,
            outfitEn = (object[]?)null,
            outfitVi = (object[]?)null,
            accessories = (object[]?)null,
            isHighlight = false
        });
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        // GET trả modelId đúng
        var get = await client.GetAsync($"/api/v1/admin/products/{dollId}");
        var detail = await get.Content.ReadFromJsonAsync<JsonElement>();
        detail.GetProperty("modelId").GetGuid().Should().Be(characterId);
    }

    [Fact]
    public async Task SetModel_SameCharacterOnTwoProducts_Returns409()
    {
        var client = await GetClientAsync();
        var first = await CreateDollAsync(client, "model-first");
        var second = await CreateDollAsync(client, "model-second");
        var characterId = await SeedCharacterAsync();

        // Gán Character cho first
        await _factory.WithDbAsync(async db =>
        {
            var p = await db.Products.FindAsync(first);
            p!.SetModel(characterId);
            await db.SaveChangesAsync();
            return 0;
        });

        // Thử gán cùng Character cho second → 409
        var put = await client.PutAsJsonAsync($"/api/v1/admin/products/{second}", new
        {
            name = "Test Doll",
            region = "Hà Nội",
            sku = (string?)null,
            slug = "model-second",
            nameVi = (string?)null,
            subtitleEn = (string?)null,
            subtitleVi = (string?)null,
            description = (string?)null,
            descriptionVi = (string?)null,
            storyEn = (string?)null,
            storyVi = (string?)null,
            stampText = (string?)null,
            material = (string?)null,
            materialVi = (string?)null,
            careEn = (string?)null,
            careVi = (string?)null,
            heightCm = (decimal?)null,
            weightGrams = (int?)null,
            price = (string?)null,
            imageUrl = (string?)null,
            modelId = characterId,
            outfitEn = (object[]?)null,
            outfitVi = (object[]?)null,
            accessories = (object[]?)null,
            isHighlight = false
        });
        put.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task SetModel_UnknownCharacter_Returns400()
    {
        var client = await GetClientAsync();
        var dollId = await CreateDollAsync(client, "model-bad");

        var put = await client.PutAsJsonAsync($"/api/v1/admin/products/{dollId}", new
        {
            name = "Test Doll",
            region = "Hà Nội",
            sku = (string?)null,
            slug = "model-bad",
            nameVi = (string?)null,
            subtitleEn = (string?)null,
            subtitleVi = (string?)null,
            description = (string?)null,
            descriptionVi = (string?)null,
            storyEn = (string?)null,
            storyVi = (string?)null,
            stampText = (string?)null,
            material = (string?)null,
            materialVi = (string?)null,
            careEn = (string?)null,
            careVi = (string?)null,
            heightCm = (decimal?)null,
            weightGrams = (int?)null,
            price = (string?)null,
            imageUrl = (string?)null,
            modelId = Guid.NewGuid(), // không tồn tại
            outfitEn = (object[]?)null,
            outfitVi = (object[]?)null,
            accessories = (object[]?)null,
            isHighlight = false
        });
        put.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}