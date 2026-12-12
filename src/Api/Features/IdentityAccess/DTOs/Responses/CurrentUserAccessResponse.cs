namespace HrAssistant.Features.IdentityAccess.DTOs.Responses;

public sealed record CurrentUserAccessResponse(
    AccessRoleResponse Role,
    bool AllOrganizations,
    IReadOnlyList<OrganizationScopeResponse> OrganizationScopes);
