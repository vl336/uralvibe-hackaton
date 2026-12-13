using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class OrganizationDirectory(ConnectionFactory connections) : IOrganizationDirectory
{
    public IReadOnlyList<OrganizationUnit> Read(CancellationToken cancellationToken)
    {
        using var connection = connections.Open(cancellationToken);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ou_id, ou_name, div_name, ent_name, shop_name
            FROM v_org_path
            WHERE is_actual = 1
            ORDER BY div_name, ent_name, shop_name, ou_lvl, ou_name
            """;
        using var rows = command.ExecuteReader();
        var units = new List<OrganizationUnit>();
        while (rows.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = rows.GetString(1);
            var path = new[] { 2, 3, 4 }.Where(i => !rows.IsDBNull(i))
                .Select(rows.GetString).Append(name).Distinct();
            units.Add(new OrganizationUnit(rows.GetInt32(0), name, string.Join(" / ", path)));
        }

        return units;
    }
}
