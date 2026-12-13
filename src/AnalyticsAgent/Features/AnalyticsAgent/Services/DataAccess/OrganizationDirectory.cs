using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class OrganizationDirectory(ConnectionFactory connections, IAnalyticsDataVersion version) : IOrganizationDirectory
{
    private readonly Lock sync = new();
    private string? loadedVersion;
    private IReadOnlyList<OrganizationUnit> activeUnits = [];
    private HashSet<int> knownIds = [];

    public bool ContainsAllIncludingHistorical(IEnumerable<int> unitIds, CancellationToken cancellationToken)
    {
        lock (sync)
        {
            EnsureLoaded(cancellationToken);
            return unitIds.All(knownIds.Contains);
        }
    }

    public IReadOnlyList<OrganizationUnit> Read(CancellationToken cancellationToken)
    {
        lock (sync)
        {
            EnsureLoaded(cancellationToken);
            return activeUnits;
        }
    }

    private void EnsureLoaded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var current = version.Current;
        if (current == loadedVersion) return;
        if (current is null)
        {
            activeUnits = [];
            knownIds = [];
            loadedVersion = null;
            return;
        }

        using var connection = connections.Open(cancellationToken);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ou_id, ou_name, div_name, ent_name, shop_name, is_actual
            FROM v_org_path
            ORDER BY div_name, ent_name, shop_name, ou_lvl, ou_name
            """;
        using var rows = command.ExecuteReader();
        var units = new List<OrganizationUnit>();
        var ids = new HashSet<int>();
        while (rows.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var id = rows.GetInt32(0);
            ids.Add(id);
            if (!rows.GetBoolean(5)) continue;
            var name = rows.GetString(1);
            var path = new[] { 2, 3, 4 }.Where(i => !rows.IsDBNull(i))
                .Select(rows.GetString).Append(name).Distinct();
            units.Add(new OrganizationUnit(id, name, string.Join(" / ", path)));
        }

        activeUnits = units.AsReadOnly();
        knownIds = ids;
        loadedVersion = current;
    }
}
