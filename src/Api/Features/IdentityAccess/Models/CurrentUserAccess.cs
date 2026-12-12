namespace HrAssistant.Features.IdentityAccess.Models;

internal sealed record CurrentUserAccess(
    AccessRoleDefinition Role,
    bool AllOrganizations,
    IReadOnlyList<OrganizationScopeDefinition> OrganizationScopes);
