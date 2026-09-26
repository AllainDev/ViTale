using FluentValidation;
using Application.DTOs;
using System.Linq;

namespace WebApi.Validators;

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required");

        // Chỉ áp chính sách cho mật khẩu MỚI; CurrentPassword có thể là mật khẩu cũ
        // không thoả chính sách hiện tại — không được chặn người dùng đổi sang mật khẩu mạnh hơn.
        RuleFor(x => x.NewPassword)
            .ApplyPasswordPolicy()
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must be different from current password");
    }
}