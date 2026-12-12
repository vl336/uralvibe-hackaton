using System.Text.Json;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Helpers;

internal static class AnalyticsAccessResolver
{
    public static AnalyticsAccess Resolve(
        string role, string[] permissions, string grantsJson,
        bool? allOrganizations, string? scopesJson)
    {
        if (!permissions.Contains(AccessRoleCatalog.ExecuteAnalytics))
        {
            return AnalyticsAccess.Denied;
        }

        try
        {
            var scope = ResolveScope(role, allOrganizations, scopesJson);
            var grants = JsonSerializer.Deserialize<DataGrantDefinition[]>(grantsJson, JsonSerializerOptions.Web);
            if (!scope.IsAllowed || grants is null || !grants.All(IsReadGrant))
            {
                return AnalyticsAccess.Denied;
            }

            return scope with
            {
                Grants = grants.Select(grant => new AnalyticsGrant(
                    grant.SourceKey, grant.AllowedColumns, grant.AllowedMetrics)).ToArray(),
                CanShare = permissions.Contains(AccessRoleCatalog.ShareReports)
            };
        }
        catch (JsonException)
        {
            return AnalyticsAccess.Denied;
        }
    }

    private static AnalyticsAccess ResolveScope(string role, bool? allOrganizations, string? scopesJson)
    {
        var canAccessCompany = role is AccessRoleCatalog.AdminRoleCode or AccessRoleCatalog.HrRoleCode;
        if (!canAccessCompany && role != AccessRoleCatalog.ManagerRoleCode)
        {
            return AnalyticsAccess.Denied;
        }

        // Отсутствие назначения отличается от явно пустой области.
        if (allOrganizations is null || scopesJson is null)
        {
            return canAccessCompany && allOrganizations is null && scopesJson is null
                ? AnalyticsAccess.Company
                : AnalyticsAccess.Denied;
        }

        var scopes = JsonSerializer.Deserialize<OrganizationScope[]>(scopesJson, JsonSerializerOptions.Web);
        if (scopes is null || scopes.Any(scope => scope is not { OrganizationUnitId: > 0 }))
        {
            return AnalyticsAccess.Denied;
        }

        if (allOrganizations.Value)
        {
            return canAccessCompany && scopes.Length == 0
                ? AnalyticsAccess.Company
                : AnalyticsAccess.Denied;
        }

        return new AnalyticsAccess(false, scopes);
    }

    private static bool IsReadGrant(DataGrantDefinition grant) =>
        grant is { Operation: "read", AllowedColumns.Count: > 0, AllowedMetrics: not null }
        && !string.IsNullOrWhiteSpace(grant.SourceKey)
        && !grant.AllowedColumns.Any(string.IsNullOrWhiteSpace)
        && !grant.AllowedMetrics.Any(string.IsNullOrWhiteSpace);
}
