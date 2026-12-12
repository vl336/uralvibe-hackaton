namespace HrAssistant.Features.IdentityAccess.DTOs.Responses;

public sealed record RegisterResponse(Guid UserId);

public sealed record TokenResponse(string AccessToken, int ExpiresIn);

public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string Name,
    string Role,
    IReadOnlyList<string> Permissions,
    bool AllOrganizations,
    IReadOnlyList<OrganizationScopeResponse> OrganizationScopes,
    bool CanViewUsage);
