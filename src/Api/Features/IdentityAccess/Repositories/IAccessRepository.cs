using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Repositories;

internal interface IAccessRepository
{
    Task<IReadOnlyList<AdminUserProfile>> GetUsersAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AccessRoleDefinition>> GetRolesAsync(CancellationToken cancellationToken);
    Task<bool> ReplaceUserRolesAsync(
        Guid userId,
        IReadOnlyList<RoleAssignmentDefinition> assignments,
        CancellationToken cancellationToken);
    Task<bool> ReplaceRolePermissionsAsync(
        string roleCode,
        IReadOnlyList<string> permissions,
        IReadOnlyList<DataGrantDefinition> dataGrants,
        CancellationToken cancellationToken);
}
