using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Security;
using Infrastructure.Services;
using Microsoft.AspNetCore.Mvc.Testing;

namespace WebApi.IntegrationTests;

/// <summary>V04 helper — tạo staff + phiên trực tiếp trong DB (bypass auth flow) để các test
/// admin không phải gọi POST /auth/login (giới hạn 5/60s/IP). Trả HttpClient đã gắn cookie + CSRF.</summary>
public static class StaffTestAuth
{
    public static Task<(HttpClient Client, Guid StaffId)> CreateClientAsync(
        ViTaleApiFactory f, StaffRole role, bool mustChangePassword = false, string? username = null)
        => CreateClientAsync(f, f, role, mustChangePassword, username);

    /// <summary>V08: tạo client từ factory con (vd thay IStorageService bằng FakeStorage); dữ liệu vẫn ghi qua <paramref name="f"/>.</summary>
    public static async Task<(HttpClient Client, Guid StaffId)> CreateClientAsync(
        ViTaleApiFactory f, WebApplicationFactory<Program> host, StaffRole role, bool mustChangePassword = false, string? username = null)
    {
        username ??= $"{role.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}"[..20];
        var raw = StaffTokens.NewSessionToken();
        var staffId = await f.WithDbAsync(async db =>
        {
            var s = AdminUser.Create(username, username, null, role,
                PasswordHasher.Hash("Integration-Pass-123"), mustChangePassword);
            s.EnableTotp("v1.placeholder", 0, DateTime.UtcNow);
            db.AdminUsers.Add(s);
            db.StaffSessions.Add(StaffSession.Create(s.Id, StaffTokens.Sha256Hex(raw),
                DateTime.UtcNow, TimeSpan.FromHours(8), "127.0.0.1", "tests"));
            await db.SaveChangesAsync();
            return s.Id;
        });
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", $"vitale_staff={raw}");
        client.DefaultRequestHeaders.Add("X-ViTale-Staff", "1");
        return (client, staffId);
    }
}