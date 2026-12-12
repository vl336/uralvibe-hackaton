namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class QuerySchema
{
    public Dictionary<SchemaRelation, IReadOnlySet<string>> Relations { get; } = [];

    public void Include(IEnumerable<string> schemas, string name, IEnumerable<string> columns)
    {
        var fields = columns.ToHashSet(StringComparer.Ordinal);
        foreach (var schema in schemas)
        {
            Relations[new SchemaRelation(schema, name)] = fields;
        }
    }
}

internal readonly record struct SchemaRelation(string Schema, string Name);
