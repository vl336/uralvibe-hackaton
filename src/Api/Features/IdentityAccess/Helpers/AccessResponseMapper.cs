using HrAssistant.Features.IdentityAccess.DTOs.Responses;
using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Helpers;

internal static class AccessResponseMapper
{
    public static AccessRoleResponse ToResponse(AccessRoleDefinition role) => new(
        role.Code,
        role.Name,
        role.Permissions,
        role.DataGrants.Select(grant => new DataGrantResponse(
            grant.SourceKey, grant.AllowedColumns, grant.AllowedMetrics, grant.Operation)).ToArray());

    public static OrganizationScopeResponse ToResponse(OrganizationScopeDefinition scope) =>
        new(scope.OrganizationUnitId, scope.IncludeChildren);
}
