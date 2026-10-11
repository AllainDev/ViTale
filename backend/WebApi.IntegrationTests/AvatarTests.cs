using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebApi.IntegrationTests;

/// <summary>Ảnh đại diện: 1 ảnh/tài khoản trên R2, đổi ảnh xoá ảnh cũ, xoá ảnh về mặc định.</summary>
[Collection("api")]
public class AvatarTests
{
    private readonly ViTaleApiFactory _factory;
    private readonly FakeStorage _fake = new();
    private readonly WebApplicationFactory<Program> _host;

    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13 };

    public AvatarTests(ViTaleApiFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IStorageService>();
            s.AddSingleton<IStorageService>(_fake);
        }));
    }

    private async Task<(HttpClient Client, Guid AccountId)> MemberAsync()
    {
        _ = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var email = $"itest-avatar-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Avatar");
        account.MarkEmailVerified();
        db.PassportAccounts.Add(account);
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.Travelers.Add(traveler);
        await db.SaveChangesAsync();
        var client = _host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GenerateJwt(traveler.Id, email, true));
        return (client, account.Id);
    }

    private static MultipartFormDataContent Form(byte[] bytes, string name = "a.png")
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), "file", name);
        return form;
    }

    private Task<string?> KeyOf(Guid accountId) =>
        _factory.WithDbAsync(db => db.PassportAccounts.AsNoTracking().Where(a => a.Id == accountId).Select(a => a.AvatarKey).SingleAsync());

    [Fact]
    public async Task Upload_Replace_Delete_KeepsOneObject()
    {
        var (client, accountId) = await MemberAsync();

        (await client.PostAsync("/api/v1/me/avatar", Form(Png))).StatusCode.Should().Be(HttpStatusCode.OK);
        var first = await KeyOf(accountId);
        first.Should().StartWith($"avatars/{accountId:N}/").And.EndWith(".png");
        _fake.Contains(first!).Should().BeTrue();

        var profile = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/profile");
        profile.GetProperty("avatarUrl").GetString().Should().Be($"https://cdn.test/{first}");

        // Đổi ảnh ⇒ ảnh mới có, ảnh cũ bị xoá.
        (await client.PostAsync("/api/v1/me/avatar", Form(Png))).StatusCode.Should().Be(HttpStatusCode.OK);
        var second = await KeyOf(accountId);
        second.Should().NotBe(first);
        _fake.Contains(second!).Should().BeTrue();
        _fake.Contains(first!).Should().BeFalse();

        (await client.DeleteAsync("/api/v1/me/avatar")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await KeyOf(accountId)).Should().BeNull();
        _fake.Contains(second!).Should().BeFalse();
    }

    [Fact]
    public async Task Upload_RejectsNonImage_EvenWithImageName()
    {
        var (client, accountId) = await MemberAsync();
        var res = await client.PostAsync("/api/v1/me/avatar", Form("<svg onload=alert(1)>"u8.ToArray(), "x.png"));
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await KeyOf(accountId)).Should().BeNull();
    }

    [Fact]
    public async Task Upload_RequiresLogin()
    {
        var res = await _host.CreateClient().PostAsync("/api/v1/me/avatar", Form(Png));
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
