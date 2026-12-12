using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите почту.")
            .MaximumLength(320).WithMessage("Почта должна содержать не более 320 символов.")
            .EmailAddress().WithMessage("Укажите корректный адрес почты.");
        RuleFor(command => command.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите пароль.")
            .MaximumLength(128).WithMessage("Пароль должен содержать не более 128 символов.");
    }
}
