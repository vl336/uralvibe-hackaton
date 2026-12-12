using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class QuerySchema
{
    private readonly Dictionary<string, HashSet<string>> columns = new(StringComparer.OrdinalIgnoreCase);

    public void Include(JsonObject table, AnalyticsAccess access, string metric)
    {
        var name = table.Text("physical_name");
        var fields = table.Fields("columns").Select(column => column.Key).ToHashSet(StringComparer.Ordinal);
        if (access.Grants.Count != 0)
        {
            var grant = access.Grants.FirstOrDefault(g => g.SourceKey == name);
            if (grant is null || !grant.AllowedMetrics.Contains(metric)) return;
            fields.IntersectWith(grant.AllowedColumns);
        }
        if (fields.Count > 0) columns[name] = fields;
    }

    public bool Contains(string table) => columns.ContainsKey(table);

    public bool Allows(string table, string column) =>
        columns.TryGetValue(table, out var fields) && (column.Length == 0 || fields.Contains(column));
}
