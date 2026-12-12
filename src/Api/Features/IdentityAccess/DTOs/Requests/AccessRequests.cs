namespace HrAssistant.Features.IdentityAccess.DTOs.Requests;

public sealed class ReplaceUserRolesRequest
{
    public required List<UserRoleAssignmentRequest> Assignments { get; init; }
}

public sealed class UserRoleAssignmentRequest
{
    public required string RoleCode { get; init; }
    public bool AllOrganizations { get; init; }
    public required List<OrganizationScopeRequest> OrganizationScopes { get; init; }
}

public sealed record OrganizationScopeRequest(int OrganizationUnitId, bool IncludeChildren);

public sealed class ReplaceRolePermissionsRequest
{
    public required List<string> Permissions { get; init; }
    public required List<DataGrantRequest> DataGrants { get; init; }
}

public sealed class DataGrantRequest
{
    public required string SourceKey { get; init; }
    public required List<string> AllowedColumns { get; init; }
    public required List<string> AllowedMetrics { get; init; }
    public string Operation { get; init; } = "read";
}
