using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(command => command.Token).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Токен подтверждения почты отсутствует.")
            .MaximumLength(256).WithMessage("Токен подтверждения почты некорректен.");
    }
}
