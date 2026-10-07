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

/// <summary>V08: upload .glb thẳng lên R2 bằng URL ký sẵn + server xác minh (kho giả <see cref="FakeStorage"/>).</summary>
[Collection("api")]
public class ModelUploadTests
{
    private readonly ViTaleApiFactory _factory;
    private readonly FakeStorage _fake = new();
    private readonly WebApplicationFactory<Program> _host;

    public ModelUploadTests(ViTaleApiFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IStorageService>();
            s.AddSingleton<IStorageService>(_fake);
        }));
    }

    private Task<(HttpClient Client, Guid StaffId)> ManagerAsync() =>
        StaffTestAuth.CreateClientAsync(_factory, _host, StaffRole.Manager);

    private async Task<Guid> SeedModelAsync() =>
        await _factory.WithDbAsync(async db =>
        {
            var c = Character.CreateEmpty($"Upload {Guid.NewGuid():N}"[..20], null, null, "");
            db.Characters.Add(c);
            await db.SaveChangesAsync();
            return c.Id;
        });

    private static byte[] ValidGlb()
    {
        var bytes = new List<byte>();
        bytes.AddRange("glTF"u8.ToArray());
        bytes.AddRange(new byte[] { 0x02, 0x00, 0x00, 0x00 });
        bytes.AddRange(BitConverter.GetBytes((uint)112));
        bytes.AddRange(Enumerable.Repeat((byte)0x2A, 100));
        return bytes.ToArray();
    }

    private static async Task<string?> ErrorCode(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString();

    private async Task<string> UploadUrlKeyAsync(HttpClient client, Guid modelId)
    {
        var res = await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/upload-url", new { fileName = "nangtam.glb", sizeBytes = 2048 });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("key").GetString()!;
    }

    [Fact]
    public async Task UploadUrl_RejectsNonGlb()
    {
        var modelId = await SeedModelAsync();
        var (client, _) = await ManagerAsync();
        var res = await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/upload-url", new { fileName = "a.gltf", sizeBytes = 1000 });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrorCode(res)).Should().Be("MODEL_FILE_INVALID");
    }

    [Fact]
    public async Task UploadUrl_RejectsTooLarge()
    {
        var modelId = await SeedModelAsync();
        var (client, _) = await ManagerAsync();
        var res = await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/upload-url", new { fileName = "a.glb", sizeBytes = 60_000_000 });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrorCode(res)).Should().Be("MODEL_FILE_TOO_LARGE");
    }

    [Fact]
    public async Task UploadUrl_Ok()
    {
        var modelId = await SeedModelAsync();
        var (client, _) = await ManagerAsync();
        var res = await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/upload-url", new { fileName = "Nàng Tấm.GLB", sizeBytes = 2048 });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        var key = body.GetProperty("key").GetString()!;
        key.Should().StartWith($"models/{modelId}/").And.EndWith(".glb");
        body.GetProperty("contentType").GetString().Should().Be("model/gltf-binary");
        body.GetProperty("uploadUrl").GetString().Should().Be($"https://fake-r2/{key}?sig=1");
    }

    [Fact]
    public async Task Confirm_WrongPrefix()
    {
        var modelId = await SeedModelAsync();
        var (client, _) = await ManagerAsync();
        var res = await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/confirm-upload", new { key = $"models/{Guid.NewGuid()}/x.glb" });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrorCode(res)).Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task Confirm_NotGlb_DeletesObject()
    {
        var modelId = await SeedModelAsync();
        var (client, _) = await ManagerAsync();
        var key = await UploadUrlKeyAsync(client, modelId);
        _fake.Put(key, "hello world!!"u8.ToArray());

        var res = await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/confirm-upload", new { key });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrorCode(res)).Should().Be("MODEL_FILE_INVALID");
        _fake.Contains(key).Should().BeFalse("file không hợp lệ phải bị xoá khỏi R2");
    }

    [Fact]
    public async Task Confirm_ValidGlb_AttachesFile()
    {
        var modelId = await SeedModelAsync();
        var (client, staffId) = await ManagerAsync();
        var key = await UploadUrlKeyAsync(client, modelId);
        var glb = ValidGlb();
        _fake.Put(key, glb);

        var res = await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/confirm-upload", new { key });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        var dto = await res.Content.ReadFromJsonAsync<JsonElement>();
        dto.GetProperty("hasFile").GetBoolean().Should().BeTrue();
        dto.GetProperty("modelUrl").GetString().Should().Be($"https://cdn.test/{key}");
        dto.GetProperty("modelSizeBytes").GetInt64().Should().Be(glb.Length);

        var audited = await _factory.WithDbAsync<bool>(db => db.StaffAuditLogs.AnyAsync(l =>
            l.Action == "model.file_uploaded" && l.EntityId == modelId.ToString() && l.StaffId == staffId));
        audited.Should().BeTrue();
    }

    [Fact]
    public async Task Confirm_Replace_DeletesOldObject()
    {
        var modelId = await SeedModelAsync();
        var (client, _) = await ManagerAsync();

        var first = await UploadUrlKeyAsync(client, modelId);
        _fake.Put(first, ValidGlb());
        (await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/confirm-upload", new { key = first }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        // key có giây + 8 hex ngẫu nhiên ⇒ lần 2 luôn khác lần 1
        var second = await UploadUrlKeyAsync(client, modelId);
        second.Should().NotBe(first);
        _fake.Put(second, ValidGlb());
        (await client.PostAsJsonAsync($"/api/v1/admin/models/{modelId}/confirm-upload", new { key = second }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        _fake.Contains(first).Should().BeFalse("file cũ phải bị xoá khi thay model");
        _fake.Contains(second).Should().BeTrue();
    }

    [Fact]
    public async Task CatalogPresign_RejectsGlb()
    {
        var (client, _) = await ManagerAsync();
        var res = await client.GetAsync("/api/v1/admin/upload-presigned-url?fileName=a.glb&contentType=model/gltf-binary");
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
