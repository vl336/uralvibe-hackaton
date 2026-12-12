namespace HrAssistant.Features.IdentityAccess.DTOs.Responses;

public sealed record AdminUserResponse(
    Guid Id,
    string Email,
    string Name,
    string AccountRole,
    IReadOnlyList<UserRoleAssignmentResponse> Assignments);

public sealed record UserRoleAssignmentResponse(
    string RoleCode,
    bool AllOrganizations,
    IReadOnlyList<OrganizationScopeResponse> OrganizationScopes);

public sealed record OrganizationScopeResponse(int OrganizationUnitId, bool IncludeChildren);

public sealed record AccessRoleResponse(
    string Code,
    string Name,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<DataGrantResponse> DataGrants);

public sealed record AccessRolesResponse(
    IReadOnlyList<string> AvailablePermissions,
    IReadOnlyList<AccessRoleResponse> Roles);

public sealed record DataGrantResponse(
    string SourceKey,
    IReadOnlyList<string> AllowedColumns,
    IReadOnlyList<string> AllowedMetrics,
    string Operation);
