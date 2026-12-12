using FluentValidation;
using HrAssistant.Features.IdentityAccess.Commands;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Validation;

internal sealed class ReplaceRolePermissionsCommandValidator : AbstractValidator<ReplaceRolePermissionsCommand>
{
    public ReplaceRolePermissionsCommandValidator()
    {
        RuleFor(command => command.RoleCode).Must(IsKnownRole).WithMessage("Указана неизвестная роль.");
        RuleFor(command => command.Permissions)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(permissions => permissions.All(permission => AccessRoleCatalog.PermissionCodes.Contains(permission))
                && permissions.Distinct(StringComparer.Ordinal).Count() == permissions.Count)
            .Must((command, permissions) => AreAllowedPermissions(command.RoleCode.Trim(), permissions))
            .WithMessage("Есть неизвестные или повторяющиеся разрешения.");
        RuleFor(command => command.DataGrants)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must((command, grants) => AreAllowedGrants(command.RoleCode.Trim(), grants))
            .WithMessage("Этой роли нельзя назначать разрешения на HR-данные.")
            .Must(HaveUniqueSources)
            .WithMessage("Источник и операция должны быть уникальны.");

        RuleForEach(command => command.DataGrants).ChildRules(grant =>
        {
            grant.RuleFor(item => item.SourceKey).Must(IsSafeIdentifier).WithMessage("Некорректный источник.");
            grant.RuleFor(item => item.Operation).Equal("read").WithMessage("Поддерживается только операция read.");
            grant.RuleFor(item => item.AllowedColumns)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .Must(columns => columns.Count > 0 && columns.All(IsSafeIdentifier)
                    && columns.Distinct(StringComparer.Ordinal).Count() == columns.Count)
                .WithMessage("Источник должен содержать уникальные допустимые колонки.");
            grant.RuleFor(item => item.AllowedMetrics)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .Must(metrics => metrics.All(IsSafeIdentifier)
                    && metrics.Distinct(StringComparer.Ordinal).Count() == metrics.Count)
                .WithMessage("Некорректный список метрик.");
        });
    }

    private static bool IsKnownRole(string? roleCode) =>
        !string.IsNullOrWhiteSpace(roleCode)
        && AccessRoleCatalog.RoleCodes.Contains(roleCode.Trim(), StringComparer.OrdinalIgnoreCase);

    private static bool HaveUniqueSources(IReadOnlyList<DataGrantDefinition> grants) =>
        grants.Select(grant => (grant.SourceKey, grant.Operation))
            .Distinct().Count() == grants.Count;

    private static bool AreAllowedPermissions(string roleCode, IReadOnlyList<string> permissions)
    {
        if (roleCode.Equals(AccessRoleCatalog.AdminRoleCode, StringComparison.OrdinalIgnoreCase))
        {
            return permissions.Contains(AccessRoleCatalog.ManageRoles)
                && permissions.All(permission => permission is AccessRoleCatalog.ManageRoles or AccessRoleCatalog.ExecuteAnalytics);
        }

        if (roleCode.Equals(AccessRoleCatalog.MemberRoleCode, StringComparison.OrdinalIgnoreCase))
        {
            return permissions.Count == 0;
        }

        return !permissions.Contains(AccessRoleCatalog.ManageRoles, StringComparer.Ordinal);
    }

    private static bool AreAllowedGrants(string roleCode, IReadOnlyList<DataGrantDefinition> grants) =>
        !roleCode.Equals(AccessRoleCatalog.AdminRoleCode, StringComparison.OrdinalIgnoreCase)
        && !roleCode.Equals(AccessRoleCatalog.MemberRoleCode, StringComparison.OrdinalIgnoreCase)
        || grants.Count == 0;

    private static bool IsSafeIdentifier(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= 128
        && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '.' or '-');
}
