using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>V05: tách controller theo role — Manager không dùng API người dùng, Admin không dùng API sản phẩm.</summary>
[Collection("api")]
public class StaffRoleSeparationTests
{
    private readonly ViTaleApiFactory _factory;
    public StaffRoleSeparationTests(ViTaleApiFactory factory) => _factory = factory;

    private static HttpRequestMessage Build(string method, string url) => new(new HttpMethod(method), url)
    {
        Content = method == "GET" ? null : new StringContent("{}", Encoding.UTF8, "application/json")
    };

    private static async Task AssertForbiddenRole(HttpResponseMessage res)
    {
        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("errorCode").GetString().Should().Be("FORBIDDEN_ROLE");
    }

    [Theory]
    [InlineData("GET", "/api/v1/admin/users")]
    [InlineData("PATCH", "/api/v1/admin/users/00000000-0000-0000-0000-000000000001/verify-email")]
    public async Task Manager_CannotUseAdminEndpoints(string method, string url)
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        await AssertForbiddenRole(await client.SendAsync(Build(method, url)));
    }

    [Theory]
    [InlineData("GET", "/api/v1/admin/products")]
    [InlineData("GET", "/api/v1/admin/dolls")]
    [InlineData("GET", "/api/v1/admin/characters")]
    [InlineData("GET", "/api/v1/admin/regions")]
    [InlineData("GET", "/api/v1/admin/checkpoints")]
    [InlineData("POST", "/api/v1/admin/products")]
    public async Task Admin_CannotUseManagerEndpoints(string method, string url)
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        await AssertForbiddenRole(await client.SendAsync(Build(method, url)));
    }

    [Fact]
    public async Task Manager_CanListProducts()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var res = await client.GetAsync("/api/v1/admin/products");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_CanListUsers_WithoutSecrets()
    {
        await _factory.WithDbAsync(async db =>
        {
            var acc = Domain.Entities.PassportAccount.CreateWithEmailPassword(
                $"role-sep-{Guid.NewGuid():N}@example.com", BCrypt.Net.BCrypt.HashPassword("UserTest123!", 4), "Role Sep");
            acc.GenerateEmailVerificationToken();
            db.PassportAccounts.Add(acc);
            await db.SaveChangesAsync();
            return 0;
        });

        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var res = await client.GetAsync("/api/v1/admin/users");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var raw = await res.Content.ReadAsStringAsync();
        raw.Should().Contain("\"data\"");
        raw.Should().NotContain("passwordHash");
        raw.Should().NotContain("emailVerificationToken");
        raw.Should().NotContain("passwordResetToken");
    }

    [Fact]
    public async Task Anonymous_Gets401()
    {
        var anon = _factory.CreateClient();
        var res = await anon.GetAsync("/api/v1/admin/products");
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("errorCode").GetString().Should().Be("STAFF_UNAUTHENTICATED");
    }

    [Fact]
    public async Task Mutation_WritesAuditLog()
    {
        var (client, staffId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        var res = await client.PostAsJsonAsync("/api/v1/admin/products", new
        {
            name = $"Audit Doll {Guid.NewGuid():N}",
            region = "Huế",
            productType = "Doll",
            isHighlight = false
        });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var productId = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid().ToString();

        var found = await _factory.WithDbAsync<bool>(db => db.StaffAuditLogs.AnyAsync(l =>
            l.Action == "product.created" && l.StaffId == staffId && l.EntityId == productId));
        found.Should().BeTrue("POST products phải ghi staff_audit_logs action product.created với staff_id đúng");
    }
}
