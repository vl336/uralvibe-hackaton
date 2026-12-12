using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class UpdateCurrentUserNameCommandValidator : AbstractValidator<UpdateCurrentUserNameCommand>
{
    public UpdateCurrentUserNameCommandValidator()
    {
        RuleFor(command => command.Name).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Укажите имя.")
            .MaximumLength(160).WithMessage("Имя должно содержать не более 160 символов.");
    }
}
