using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Helpers;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class QuerySchema
{
    public Dictionary<SchemaRelation, IReadOnlySet<string>> Relations { get; } = [];

    public void Include(IEnumerable<string> schemas, JsonObject table)
    {
        var name = table.Text("physical_name");
        var fields = table.Fields("columns").Select(column => column.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var schema in schemas)
        {
            Relations[new SchemaRelation(schema, name)] = fields;
        }
    }
}

internal readonly record struct SchemaRelation(string Schema, string Name);
