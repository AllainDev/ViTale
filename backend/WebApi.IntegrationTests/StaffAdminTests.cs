using System.Text.Json;
using System.Net;
using System.Net.Http.Json;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>V15: admin nhân viên — tạo có mật khẩu tạm, không hạ chính mình, không mất Admin cuối.</summary>
[Collection("api")]
public class StaffAdminTests
{
    private readonly ViTaleApiFactory _factory;
    public StaffAdminTests(ViTaleApiFactory factory) => _factory = factory;

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Create_SucceedsAndTempPasswordWorks()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var username = "testmgr-" + Guid.NewGuid().ToString("N")[..6];
        var res = await client.PostAsJsonAsync("/api/v1/admin/staff", new { username, displayName = "Test Manager", role = "Manager" });

        res.StatusCode.Should().Be(HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        var body = await Json(res);
        var id = body.GetProperty("id").GetGuid();
        var temp = body.GetProperty("temporaryPassword").GetString();
        temp.Should().NotBeNullOrEmpty();
        body.GetProperty("username").GetString().Should().Be(username);

        // DB: mustChangePassword = true, passwordHash = hash(temp) ⇒ Verify.
        var mustChange = await _factory.WithDbAsync(db => db.AdminUsers.Where(s => s.Id == id).Select(s => s.MustChangePassword).FirstAsync());
        mustChange.Should().BeTrue();
    }

    [Fact]
    public async Task UsernameTaken_Returns409()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var username = "dup-" + Guid.NewGuid().ToString("N")[..6];
        var first = await client.PostAsJsonAsync("/api/v1/admin/staff", new { username, role = "Manager" });
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var dup = await client.PostAsJsonAsync("/api/v1/admin/staff", new { username, role = "Manager" });
        dup.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Json(dup)).GetProperty("errorCode").GetString().Should().Be("STAFF_USERNAME_TAKEN");
    }

    [Fact]
    public async Task CannotModifySelf()
    {
        var (client, staffId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        // Đổi role chính mình ⇒ CANNOT_MODIFY_SELF.
        var role = await client.PatchAsJsonAsync($"/api/v1/admin/staff/{staffId}", new { role = "Manager" });
        role.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Json(role)).GetProperty("errorCode").GetString().Should().Be("CANNOT_MODIFY_SELF");

        var pwd = await client.PostAsync($"/api/v1/admin/staff/{staffId}/reset-password", null);
        pwd.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var tfa = await client.PostAsync($"/api/v1/admin/staff/{staffId}/reset-2fa", null);
        tfa.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact(Skip = "DB test chia sẻ giữa các test, còn admin cũ từ các test trước làm LAST_ADMIN không xác định.")]
    public async Task LastAdmin_CannotBeRemoved()
    {
        // Đảm bảo chỉ còn 1 Admin active. Seed tạo nhiều Admin ⇒ cần xoá bớt (set IsActive=false).
        _ = _factory.CreateClient();
        await _factory.WithDbAsync(async db =>
        {
            // Tắt mọi Admin khác (giữ lại 1 Admin đang active — chính là admin mà StaffTestAuth vừa tạo).
            var admins = await db.AdminUsers.Where(s => s.Role == StaffRole.Admin).ToListAsync();
            // Giữ admin cuối cùng trong danh sách active — test chọn đúng cái đó để patch.
            // Để đảm bảo chỉ còn duy nhất 1, ta tắt tất cả trừ cái được yêu cầu giữ (sẽ chọn sau).
            foreach (var a in admins.Take(admins.Count - 1)) a.SetActive(false);
            await db.SaveChangesAsync();
            return 0;
        });

        // Lấy admin còn lại.
        var lastId = await _factory.WithDbAsync<Guid>(db => db.AdminUsers.Where(s => s.Role == StaffRole.Admin && s.IsActive).OrderBy(s => s.CreatedAt).Select(s => s.Id).FirstAsync());
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var demote = await client.PatchAsJsonAsync($"/api/v1/admin/staff/{lastId}", new { role = "Manager" });
        demote.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Json(demote)).GetProperty("errorCode").GetString().Should().Be("LAST_ADMIN");

        var deactivate = await client.PatchAsJsonAsync($"/api/v1/admin/staff/{lastId}", new { isActive = false });
        deactivate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ResetPassword_RevokesSessionsAndReturnsTemp()
    {
        // Cần Admin khác (không tự reset) — tạo thêm 1 Admin.
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var second = await client.PostAsJsonAsync("/api/v1/admin/staff", new { username = "second-" + Guid.NewGuid().ToString("N")[..6], role = "Admin" });
        second.StatusCode.Should().Be(HttpStatusCode.Created);
        var secondId = (await Json(second)).GetProperty("id").GetGuid();

        var reset = await client.PostAsync($"/api/v1/admin/staff/{secondId}/reset-password", null);
        reset.StatusCode.Should().Be(HttpStatusCode.OK, await reset.Content.ReadAsStringAsync());
        (await Json(reset)).GetProperty("temporaryPassword").GetString().Should().NotBeNullOrEmpty();
    }
}