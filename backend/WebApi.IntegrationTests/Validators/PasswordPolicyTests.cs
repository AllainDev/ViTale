using Application.DTOs;
using FluentValidation.TestHelper;
using WebApi.Validators;

namespace WebApi.IntegrationTests.Validators;

/// <summary>TASK-21: chính sách mật khẩu khớp contract ViTale.Auth.http + NIST.</summary>
public class PasswordPolicyTests
{
    private readonly RegisterRequestValidator _sut = new();

    private static RegisterRequest Req(string password) => new("a@b.com", password, "Test User");

    [Theory]
    [InlineData("SecurePass123!")]                  // đủ mọi điều kiện
    [InlineData("Con meo ngoi tren tham 2026!")]    // passphrase CÓ dấu cách
    [InlineData("Xin chào Hà Nội 2026!")]           // Unicode + dấu cách
    public void AcceptsValidPasswords(string password) =>
        _sut.TestValidate(Req(password)).ShouldNotHaveValidationErrorFor(x => x.Password);

    [Theory]
    [InlineData("Sec1!",           "quá ngắn")]
    [InlineData("SecurePass123",   "thiếu ký tự đặc biệt")]
    [InlineData("SecurePass!",     "thiếu chữ số")]
    [InlineData("securepass123!",  "thiếu chữ hoa")]
    [InlineData("SECUREPASS123!",  "thiếu chữ thường")]
    [InlineData("",                "rỗng")]
    public void RejectsInvalidPasswords(string password, string why) =>
        _sut.TestValidate(Req(password))
            .ShouldHaveValidationErrorFor(x => x.Password)
            .Should().NotBeEmpty(why);

    [Fact]
    public void RejectsPasswordLongerThanMax() =>
        _sut.TestValidate(Req(new string('A', 129) + "a1!"))
            .ShouldHaveValidationErrorFor(x => x.Password);

    [Fact]
    public void AcceptsPasswordAtMaxLength()
    {
        var pwd = "Aa1!" + new string('x', PasswordRules.MaxLength - 4);
        pwd.Should().HaveLength(PasswordRules.MaxLength);
        _sut.TestValidate(Req(pwd)).ShouldNotHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void ResetAndChange_UseTheSamePolicy()
    {
        new ResetPasswordRequestValidator()
            .TestValidate(new ResetPasswordRequest(new string('a', 32), "SecurePass123"))
            .ShouldHaveValidationErrorFor(x => x.NewPassword);
        new ChangePasswordRequestValidator()
            .TestValidate(new ChangePasswordRequest("old-weak", "SecurePass123"))
            .ShouldHaveValidationErrorFor(x => x.NewPassword);
    }

    [Fact]
    public void Change_DoesNotApplyPolicyToCurrentPassword() =>
        new ChangePasswordRequestValidator()
            .TestValidate(new ChangePasswordRequest("old", "SecurePass123!"))
            .ShouldNotHaveValidationErrorFor(x => x.CurrentPassword);

    [Fact]
    public void Login_DoesNotApplyPolicy() =>
        new LoginRequestValidator()
            .TestValidate(new LoginRequest("a@b.com", "short"))
            .ShouldNotHaveValidationErrorFor(x => x.Password);

    /// <summary>
    /// Chứng minh giới hạn của thư viện (TASK-21 §6.4): BCrypt bỏ qua mọi byte sau vị trí 72.
    /// Đây là lý do cần MaxLength — và vì sao 73–128 byte vẫn bị cắt (F-034).
    /// </summary>
    [Fact]
    public void BCrypt_IgnoresBytesAfter72()
    {
        var a = new string('x', 72) + "AAAA";
        var b = new string('x', 72) + "BBBB";
        var hash = BCrypt.Net.BCrypt.HashPassword(a, workFactor: 4);
        BCrypt.Net.BCrypt.Verify(b, hash).Should().BeTrue();
    }
}
