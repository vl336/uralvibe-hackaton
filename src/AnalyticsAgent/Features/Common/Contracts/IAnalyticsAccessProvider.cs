using System.Security.Cryptography;
using System.Text.Json;

namespace HrAssistant.Features.Common.Contracts;

public interface IAnalyticsAccessProvider
{
    Task<AnalyticsAccess> GetAsync(CancellationToken cancellationToken);
}

public sealed record OrganizationScope(int OrganizationUnitId, bool IncludeChildren);

public sealed record AnalyticsGrant(
    string SourceKey, IReadOnlyList<string> AllowedColumns, IReadOnlyList<string> AllowedMetrics);

public sealed record AnalyticsAccess(bool AllOrganizations, IReadOnlyList<OrganizationScope> Organizations)
{
    public static AnalyticsAccess Company { get; } = new(true, []);
    public static AnalyticsAccess Denied { get; } = new(false, []);

    public bool CanShare { get; init; }
    public IReadOnlyList<AnalyticsGrant> Grants { get; init; } = [];

    public bool IsAllowed => AllOrganizations
        ? Organizations.Count == 0
        : Organizations.Count > 0 && Organizations.All(x => x.OrganizationUnitId > 0);

    // Область данных должна оставаться одинаковой при перестановке назначений.
    public string ScopeKey
    {
        get
        {
            var scope = new
            {
                AllOrganizations,
                Organizations = Organizations.Distinct().OrderBy(x => x.OrganizationUnitId).ThenBy(x => x.IncludeChildren),
                Grants = Grants.OrderBy(g => g.SourceKey, StringComparer.Ordinal).Select(g => new
                {
                    g.SourceKey,
                    Columns = g.AllowedColumns.Order(StringComparer.Ordinal),
                    Metrics = g.AllowedMetrics.Order(StringComparer.Ordinal)
                })
            };
            return "v1:" + Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(scope)));
        }
    }
}
