namespace HrAssistant.Features.IdentityAccess.Models;

internal sealed record DataGrantDefinition(
    string SourceKey,
    IReadOnlyList<string> AllowedColumns,
    IReadOnlyList<string> AllowedMetrics,
    string Operation);

internal sealed record OrganizationScopeDefinition(int OrganizationUnitId, bool IncludeChildren);

internal sealed record RoleAssignmentDefinition(
    string RoleCode,
    bool AllOrganizations,
    IReadOnlyList<OrganizationScopeDefinition> OrganizationScopes);

internal sealed record AdminUserProfile(
    Guid Id,
    string Email,
    string Name,
    string AccountRole,
    IReadOnlyList<RoleAssignmentDefinition> Assignments);

internal sealed record AccessRoleDefinition(
    string Code,
    string Name,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<DataGrantDefinition> DataGrants);
