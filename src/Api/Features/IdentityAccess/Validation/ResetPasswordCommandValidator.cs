using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(command => command.Token).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Токен сброса пароля отсутствует.")
            .MaximumLength(256).WithMessage("Токен сброса пароля некорректен.");
        RuleFor(command => command.NewPassword).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите новый пароль.")
            .Length(12, 128).WithMessage("Пароль должен содержать от 12 до 128 символов.");
    }
}
