using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class ResendEmailConfirmationCommandValidator : AbstractValidator<ResendEmailConfirmationCommand>
{
    public ResendEmailConfirmationCommandValidator()
    {
        RuleFor(command => command.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите почту.")
            .MaximumLength(320).WithMessage("Почта должна содержать не более 320 символов.")
            .EmailAddress().WithMessage("Укажите корректный адрес почты.");
    }
}
