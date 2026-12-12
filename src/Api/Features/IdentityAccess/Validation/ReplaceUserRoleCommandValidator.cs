using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class ReplaceUserRoleCommandValidator : AbstractValidator<ReplaceUserRoleCommand>
{
    public ReplaceUserRoleCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.RoleCode)
            .Must(IsKnownRole)
            .WithMessage("Указана неизвестная роль.");
        RuleFor(command => command.OrganizationScopes)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must((command, scopes) => HasValidScope(
                command.RoleCode, command.AllOrganizations, scopes))
            .WithMessage("Укажите область подразделений, соответствующую роли.")
            .Must(scopes => scopes.All(scope => scope.OrganizationUnitId > 0)
                && scopes.Select(scope => scope.OrganizationUnitId).Distinct().Count() == scopes.Count)
            .WithMessage("Идентификаторы подразделений должны быть положительными и уникальными.");
    }

    private static bool IsKnownRole(string? roleCode) =>
        !string.IsNullOrWhiteSpace(roleCode)
        && AccessRoleCatalog.RoleCodes.Contains(roleCode.Trim(), StringComparer.OrdinalIgnoreCase);

    private static bool HasValidScope(
        string roleCode,
        bool allOrganizations,
        IReadOnlyList<OrganizationScopeDefinition> scopes)
    {
        return roleCode?.Trim().ToUpperInvariant() switch
        {
            AccessRoleCatalog.AdminRoleCode => scopes.Count == 0,
            AccessRoleCatalog.MemberRoleCode => !allOrganizations && scopes.Count == 0,
            AccessRoleCatalog.ManagerRoleCode => !allOrganizations && scopes.Count > 0,
            AccessRoleCatalog.HrRoleCode => allOrganizations ? scopes.Count == 0 : scopes.Count > 0,
            _ => false
        };
    }
}
