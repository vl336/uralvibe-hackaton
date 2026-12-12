using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(command => command.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите почту.")
            .MaximumLength(320).WithMessage("Почта должна содержать не более 320 символов.")
            .EmailAddress().WithMessage("Укажите корректный адрес почты.");
        RuleFor(command => command.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите пароль.")
            .Length(12, 128).WithMessage("Пароль должен содержать от 12 до 128 символов.");
        RuleFor(command => command.Name).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите имя.")
            .MaximumLength(160).WithMessage("Имя должно содержать не более 160 символов.");
    }
}
