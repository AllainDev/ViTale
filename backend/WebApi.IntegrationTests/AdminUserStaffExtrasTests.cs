using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Entities;
using Domain.Enums;

namespace WebApi.IntegrationTests;

/// <summary>Bổ sung V15/V16: ẩn danh có xác nhận, xuất CSV, đếm búp bê trong danh sách, phiên nhân viên.</summary>
[Collection("api")]
public class AdminUserStaffExtrasTests
{
    private readonly ViTaleApiFactory _factory;
    public AdminUserStaffExtrasTests(ViTaleApiFactory factory) => _factory = factory;

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private Task<(Guid AccountId, string Email)> SeedUserWithDollAsync(bool withDoll) => _factory.WithDbAsync(async db =>
    {
        var email = "x-" + Guid.NewGuid().ToString("N")[..8] + "@example.com";
        var acc = PassportAccount.CreateWithEmailPassword(email, "IntegrationTest123!", "Extras User");
        db.PassportAccounts.Add(acc);
        if (withDoll)
        {
            var tr = Traveler.CreateAnonymous($"x-{Guid.NewGuid():N}");
            tr.LinkAccount(acc.Id);
            db.Travelers.Add(tr);
            var doll = Product.Create($"X {Guid.NewGuid():N}"[..20], "Huế", ProductType.Doll);
            db.Products.Add(doll);
            var tk = new DollToken(doll.Id, $"VID-X-{Guid.NewGuid():N}", DateTime.UtcNow.AddYears(1));
            tk.Claim(tr.Id);
            db.DollTokens.Add(tk);
        }
        await db.SaveChangesAsync();
        return (acc.Id, email);
    });

    [Fact]
    public async Task List_ShowsDollCount_AndHasDollFilter()
    {
        var (_, email) = await SeedUserWithDollAsync(true);
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var j = await Json(await c.GetAsync($"/api/v1/admin/users?search={email}&hasDoll=true"));
        Assert.Equal(1, j.GetProperty("total").GetInt32());
        Assert.Equal(1, j.GetProperty("items")[0].GetProperty("dollCount").GetInt32());

        var none = await Json(await c.GetAsync($"/api/v1/admin/users?search={email}&hasDoll=false"));
        Assert.Equal(0, none.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Anonymize_RequiresDeleteAndConfirmText()
    {
        var (id, email) = await SeedUserWithDollAsync(false);
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var notDeleted = await c.PostAsJsonAsync($"/api/v1/admin/users/{id}/anonymize", new { confirm = "XOA VINH VIEN" });
        Assert.Equal(HttpStatusCode.Conflict, notDeleted.StatusCode);

        Assert.True((await c.DeleteAsync($"/api/v1/admin/users/{id}")).IsSuccessStatusCode);
        var wrong = await c.PostAsJsonAsync($"/api/v1/admin/users/{id}/anonymize", new { confirm = "xoa" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var ok = await c.PostAsJsonAsync($"/api/v1/admin/users/{id}/anonymize", new { confirm = "XOA VINH VIEN" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var d = await Json(await c.GetAsync($"/api/v1/admin/users/{id}"));
        Assert.NotEqual(email, d.GetProperty("email").GetString());
        Assert.NotEqual(JsonValueKind.Null, d.GetProperty("anonymizedAt").ValueKind);
    }

    [Fact]
    public async Task ExportCsv_RespectsFilter()
    {
        var (_, email) = await SeedUserWithDollAsync(false);
        var (c, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var r = await c.GetAsync($"/api/v1/admin/users/export.csv?search={email}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var text = await r.Content.ReadAsStringAsync();
        Assert.StartsWith("email,fullName", text.TrimStart('﻿'));
        Assert.Contains(email, text);
        Assert.Equal(2, text.Trim().Split('\n').Length);
    }

    [Fact]
    public async Task StaffSessions_ListAndRevoke()
    {
        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var (mgr, mgrId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);
        Assert.Equal(HttpStatusCode.OK, (await mgr.GetAsync("/api/v1/admin/products?pageSize=1")).StatusCode);

        var list = await Json(await admin.GetAsync($"/api/v1/admin/staff/{mgrId}/sessions"));
        Assert.True(list.GetProperty("total").GetInt32() >= 1);

        var staff = await Json(await admin.GetAsync("/api/v1/admin/staff"));
        var row = staff.GetProperty("items").EnumerateArray().First(x => x.GetProperty("id").GetGuid() == mgrId);
        Assert.True(row.GetProperty("totpEnabled").GetBoolean());
        Assert.False(row.GetProperty("mustChangePassword").GetBoolean());

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/v1/admin/staff/{mgrId}/revoke-sessions", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await mgr.GetAsync("/api/v1/admin/products?pageSize=1")).StatusCode);
    }
}
