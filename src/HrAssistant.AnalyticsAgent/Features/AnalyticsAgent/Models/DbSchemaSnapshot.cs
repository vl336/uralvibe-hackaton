
namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record DbSchemaSnapshot(
    IReadOnlyDictionary<SchemaRelation, IReadOnlyList<SchemaColumn>> Relations);

internal readonly record struct SchemaRelation(string Schema, string Name);

internal sealed record SchemaColumn(string Name, string DataType, bool IsNullable);
