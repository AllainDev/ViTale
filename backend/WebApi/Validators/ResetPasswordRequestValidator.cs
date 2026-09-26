using FluentValidation;
using Application.DTOs;
using System.Linq;

namespace WebApi.Validators;

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Reset token is required")
            .Length(32).WithMessage("Invalid token format");

        RuleFor(x => x.NewPassword).ApplyPasswordPolicy();
    }
}