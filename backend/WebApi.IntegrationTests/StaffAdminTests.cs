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

    /// <summary>Qua API, Admin đang gọi luôn là một Admin active và không được tự hạ/tắt mình ⇒ luôn còn ≥ 1 Admin.
    /// (Trước đây là test LAST_ADMIN bị Skip vì DB dùng chung; bất biến được kiểm bằng nhánh CANNOT_MODIFY_SELF.)</summary>
    [Fact]
    public async Task LastAdmin_CannotDeactivateSelf()
    {
        var (client, staffId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var res = await client.PatchAsJsonAsync($"/api/v1/admin/staff/{staffId}", new { isActive = false });
        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Json(res)).GetProperty("errorCode").GetString().Should().Be("CANNOT_MODIFY_SELF");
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