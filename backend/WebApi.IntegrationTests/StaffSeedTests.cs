using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Enums;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>V03 — kiểm tra seed nhân viên (Admin + Manager ở Development; cả hai bắt buộc đổi mật khẩu; không có hash "123456").</summary>
[Collection("api")]
public class StaffSeedTests
{
    private readonly ViTaleApiFactory _factory;
    public StaffSeedTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task DevelopmentSeed_CreatesAdminAndManager_MustChangePassword()
    {
        var (admin, manager) = await _factory.WithDbAsync(async db =>
        {
            var a = await db.AdminUsers.FirstOrDefaultAsync(x => x.Username == "admin");
            var m = await db.AdminUsers.FirstOrDefaultAsync(x => x.Username == "manager");
            return (a, m);
        });

        admin.Should().NotBeNull("seed Development phải tạo 'admin'");
        manager.Should().NotBeNull("seed Development phải tạo 'manager'");
        admin!.Role.Should().Be(StaffRole.Admin);
        manager!.Role.Should().Be(StaffRole.Manager);
        admin.MustChangePassword.Should().BeTrue("lần đăng nhập đầu phải bắt đổi mật khẩu + đăng ký 2FA");
        manager.MustChangePassword.Should().BeTrue();

        // Không có hash nào verify được với "123456" (F-038 — không còn seed admin/123456).
        var anyArgon = await _factory.WithDbAsync(async db =>
            await db.AdminUsers.AnyAsync(x => x.PasswordHash.StartsWith("$argon2id$")));
        anyArgon.Should().BeTrue("mật khẩu phải băm Argon2id (F-034)");
        var firstHash = await _factory.WithDbAsync(async db =>
            db.AdminUsers.First().PasswordHash);
        // BCrypt.Verify ném exception khi hash là Argon2id ⇒ bọc try/catch.
        var bcryptMatches123 = false;
        try { bcryptMatches123 = BCrypt.Net.BCrypt.Verify("123456", firstHash); } catch { /* hash không phải BCrypt */ }
        bcryptMatches123.Should().BeFalse("F-038: KHÔNG tài khoản nào có mật khẩu '123456'");
        Infrastructure.Services.PasswordHasher.Verify("123456", firstHash).Should().BeFalse(
            "PasswordHasher.Verify cũng không match '123456'");
    }
}