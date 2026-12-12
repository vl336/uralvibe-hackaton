using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Constants;

namespace HrAssistant.Features.IdentityAccess.Models;

internal sealed record AccountProfile(Guid Id, string Email, string Name, string Role, AnalyticsAccess Access)
{
    public IReadOnlyList<string> Permissions => Role switch
    {
        AccessRoleCatalog.AdminRoleCode => [AccessRoleCatalog.ManageRoles],
        _ when !Access.IsAllowed => [],
        _ when Access.CanShare => [AccessRoleCatalog.ExecuteAnalytics, AccessRoleCatalog.ShareReports],
        _ => [AccessRoleCatalog.ExecuteAnalytics]
    };
}

internal sealed record NewRefreshSession(string TokenHash, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

internal sealed record IssuedTokens(
    string AccessToken, string RefreshToken, int ExpiresIn, DateTimeOffset RefreshExpiresAt);
