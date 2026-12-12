using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Constants;

namespace HrAssistant.Features.IdentityAccess.Models;

internal sealed record AccountProfile(Guid Id, string Email, string Name, string Role, AnalyticsAccess Access)
{
    private static readonly string[] CoreUsageSources = ["f_hc_month", "f_assign", "f_move", "f_vacancy"];

    public bool CanViewUsage => Role == AccessRoleCatalog.HrRoleCode
        && Access.IsAllowed && Access.AllOrganizations
        && (Access.Grants.Count == 0
            || CoreUsageSources.All(source => Access.Grants.Any(grant => grant.SourceKey == source)));

    public IReadOnlyList<string> Permissions => Role switch
    {
        AccessRoleCatalog.AdminRoleCode when Access.IsAllowed =>
            [AccessRoleCatalog.ManageRoles, AccessRoleCatalog.ExecuteAnalytics],
        AccessRoleCatalog.AdminRoleCode => [AccessRoleCatalog.ManageRoles],
        _ when !Access.IsAllowed => [],
        _ when Access.CanShare => [AccessRoleCatalog.ExecuteAnalytics, AccessRoleCatalog.ShareReports],
        _ => [AccessRoleCatalog.ExecuteAnalytics]
    };
}

internal sealed record NewRefreshSession(string TokenHash, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

internal sealed record IssuedTokens(
    string AccessToken, string RefreshToken, int ExpiresIn, DateTimeOffset RefreshExpiresAt);
