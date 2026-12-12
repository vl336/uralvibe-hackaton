using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Helpers;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class QuerySchema
{
    private readonly Dictionary<string, HashSet<string>> columns = new(StringComparer.OrdinalIgnoreCase);

    public bool IsEmpty => columns.Count == 0;

    public void Include(JsonObject table)
    {
        columns[table.Text("physical_name")] = table.Fields("columns")
            .Select(column => column.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public bool Contains(string table) => columns.ContainsKey(table);

    public bool Allows(string table, string column) =>
        columns.TryGetValue(table, out var fields) && (column.Length == 0 || fields.Contains(column));
}
