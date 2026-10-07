using Domain.Entities;
using Domain.Enums;
using FluentAssertions;

namespace Domain.Tests.Entities;

/// <summary>V03 — hành vi domain của AdminUser (khoá, 2FA, validate mật khẩu, đổi role).</summary>
public class AdminUserTests
{
    private static AdminUser Make(string username = "alice", StaffRole? role = null) =>
        AdminUser.Create(username, "Alice", $"{username}@vitale.vn", role ?? StaffRole.Admin,
            "hash-placeholder", mustChangePassword: false);

    [Fact]
    public void Create_NormalizesUsernameAndEmail()
    {
        var u = AdminUser.Create("  Binh ", "Binh Tran", "  BINH@ViTale.VN ", StaffRole.Admin,
            "hash", mustChangePassword: false);
        u.Username.Should().Be("binh");
        u.Email.Should().Be("binh@vitale.vn");
        u.DisplayName.Should().Be("Binh Tran");
    }

    [Fact]
    public void FiveFailures_LockForFifteenMinutes()
    {
        var u = Make();
        var now = new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc);

        u.IsLockedOut(now).Should().BeFalse();
        for (int i = 0; i < 4; i++)
        {
            u.RegisterFailedLogin(now);
            u.IsLockedOut(now).Should().BeFalse($"lần {i + 1}/4 chưa khoá");
        }
        u.RegisterFailedLogin(now);   // lần 5
        u.IsLockedOut(now).Should().BeTrue();
        u.IsLockedOut(now.AddMinutes(16)).Should().BeFalse();
    }

    [Fact]
    public void SuccessfulLogin_ResetsCounterAndLockout()
    {
        var u = Make();
        var now = DateTime.UtcNow;
        for (int i = 0; i < 4; i++) u.RegisterFailedLogin(now);
        u.RegisterFailedLogin(now);                // khoá
        u.RegisterSuccessfulLogin(now);
        u.IsLockedOut(now).Should().BeFalse();
        u.FailedLoginCount.Should().Be(0);
        u.LastLoginAt.Should().Be(now);
    }

    [Fact]
    public void TryUseTotpStep_RejectsSameOrOlderStep()
    {
        var u = Make();
        u.EnableTotp("v1.enc", 99, DateTime.UtcNow);

        u.TryUseTotpStep(100).Should().BeTrue();
        u.TryUseTotpStep(100).Should().BeFalse(); // đã dùng 100
        u.TryUseTotpStep(99).Should().BeFalse();  // cũ hơn
        u.TryUseTotpStep(101).Should().BeTrue();    // mới hơn OK
    }

    [Fact]
    public void ChangePassword_ClearsMustChange()
    {
        var u = Make();
        u.SetTemporaryPassword("tmp", DateTime.UtcNow);
        u.MustChangePassword.Should().BeTrue();

        u.ChangePassword("new-hash", DateTime.UtcNow);
        u.MustChangePassword.Should().BeFalse();
        u.PasswordHash.Should().Be("new-hash");
    }

    [Fact]
    public void SetTemporaryPassword_SetsMustChange()
    {
        var u = Make();
        u.MustChangePassword.Should().BeFalse();
        u.SetTemporaryPassword("tmp", DateTime.UtcNow);
        u.MustChangePassword.Should().BeTrue();
    }

    [Theory]
    [InlineData("Short1!", "alice")]      // 7 ký tự → fail
    [InlineData("longenoughpassword", "alice")] // 18 ký tự OK
    [InlineData("AliceLongPassword", "Alice")]   // chứa username
    public void ValidatePassword(string password, string username)
    {
        var err = AdminUser.ValidatePassword(password, username);
        var expectOk = password.Length >= AdminUser.MinPasswordLength
                       && !password.Contains(username, StringComparison.OrdinalIgnoreCase);
        if (expectOk) err.Should().BeNull();
        else err.Should().NotBeNull();
    }

    [Fact]
    public void StaffSession_IsActive_AndTouch()
    {
        var now = new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc);
        var staffId = Guid.NewGuid();
        var s = StaffSession.Create(staffId, "hash-abc", now, TimeSpan.FromHours(8), "127.0.0.1", "Mozilla/5.0");

        s.IsActive(now, TimeSpan.FromMinutes(30)).Should().BeTrue();

        // Touch trong 30s → không đổi LastSeenAt
        s.Touch(now.AddSeconds(15)).Should().BeFalse();
        s.LastSeenAt.Should().Be(now);

        // Touch sau 60s → cập nhật
        s.Touch(now.AddSeconds(61)).Should().BeTrue();
        s.LastSeenAt.Should().Be(now.AddSeconds(61));

        // Rỗi quá 30 phút + 61 giây Touch → không còn hiệu lực
        s.IsActive(now.AddMinutes(32), TimeSpan.FromMinutes(30)).Should().BeFalse();

        // Revoke
        s.Revoke("logout", now);
        s.IsActive(now, TimeSpan.FromMinutes(30)).Should().BeFalse();
    }
}