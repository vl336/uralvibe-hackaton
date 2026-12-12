using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;
using HrAssistant.Features.IdentityAccess.Constants;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class ReplaceUserRolesCommandValidator : AbstractValidator<ReplaceUserRolesCommand>
{
    public ReplaceUserRolesCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Assignments)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(assignments => assignments.Select(assignment => assignment.RoleCode)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() == assignments.Count)
            .WithMessage("Роль нельзя назначить повторно.");

        RuleForEach(command => command.Assignments).ChildRules(assignment =>
        {
            assignment.RuleFor(item => item.RoleCode)
                .Must(IsKnownRole)
                .WithMessage("Указана неизвестная роль.");
            assignment.RuleFor(item => item.OrganizationScopes)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .Must((item, scopes) => item.AllOrganizations ? scopes.Count == 0 : scopes.Count > 0)
                .WithMessage("Укажите все подразделения либо непустую область подразделений.")
                .Must(scopes => scopes.All(scope => scope.OrganizationUnitId > 0)
                    && scopes.Select(scope => scope.OrganizationUnitId).Distinct().Count() == scopes.Count)
                .WithMessage("Идентификаторы подразделений должны быть положительными и уникальными.");
        });
    }

    private static bool IsKnownRole(string? roleCode) =>
        !string.IsNullOrWhiteSpace(roleCode)
        && AccessRoleCatalog.RoleCodes.Contains(roleCode.Trim(), StringComparer.OrdinalIgnoreCase);
}
