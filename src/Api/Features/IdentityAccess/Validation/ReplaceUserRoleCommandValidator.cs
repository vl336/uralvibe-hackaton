using FluentValidation;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Commands;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class ReplaceUserRoleCommandValidator : AbstractValidator<ReplaceUserRoleCommand>
{
    public ReplaceUserRoleCommandValidator(IOrganizationDirectory directory)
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
            .WithMessage("Идентификаторы подразделений должны быть положительными и уникальными.")
            .MustAsync((scopes, token) =>
            {
                if (scopes.Count == 0) return Task.FromResult(true);
                var ids = directory.Read(token).Select(unit => unit.Id).ToHashSet();
                return Task.FromResult(scopes.All(scope => ids.Contains(scope.OrganizationUnitId)));
            })
            .WithMessage("Выберите действующие подразделения из справочника.");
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
            AccessRoleCatalog.ManagerRoleCode => !allOrganizations,
            AccessRoleCatalog.HrRoleCode => allOrganizations ? scopes.Count == 0 : scopes.Count > 0,
            _ => false
        };
    }
}
