using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(command => command.UserId)
            .NotEmpty().WithMessage("Пользователь не определён.");
        RuleFor(command => command.CurrentPassword).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите текущий пароль.")
            .MaximumLength(128).WithMessage("Пароль должен содержать не более 128 символов.");
        RuleFor(command => command.NewPassword).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите новый пароль.")
            .Length(12, 128).WithMessage("Пароль должен содержать от 12 до 128 символов.")
            .NotEqual(command => command.CurrentPassword)
            .WithMessage("Новый пароль должен отличаться от текущего.");
    }
}
