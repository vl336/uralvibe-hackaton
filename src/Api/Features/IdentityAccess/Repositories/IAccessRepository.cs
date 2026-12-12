using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Repositories;

internal interface IAccessRepository
{
    Task<IReadOnlyList<AdminUserProfile>> GetUsersAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AccessRoleDefinition>> GetRolesAsync(CancellationToken cancellationToken);
    Task<CurrentUserAccess?> FindCurrentUserAccessAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> ReplaceUserRoleAsync(
        Guid userId,
        string roleCode,
        bool allOrganizations,
        IReadOnlyList<OrganizationScopeDefinition> organizationScopes,
        CancellationToken cancellationToken);
    Task<bool> ReplaceRolePermissionsAsync(
        string roleCode,
        IReadOnlyList<string> permissions,
        IReadOnlyList<DataGrantDefinition> dataGrants,
        CancellationToken cancellationToken);
}
