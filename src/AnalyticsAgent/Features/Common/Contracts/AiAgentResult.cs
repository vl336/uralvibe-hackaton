using System.Text.Json;
using System.Text.Json.Serialization;

namespace HrAssistant.Features.Common.Contracts;

public sealed record AiAgentResult(
    string Answer,
    bool NeedsClarification,
    string Model,
    IReadOnlyList<QueryDataSet> DataSets)
{
    public IReadOnlyList<string> ExecutedSql { get; init; } = [];
    public IReadOnlyList<string> ClarificationOptions { get; init; } = [];
}

public sealed record QueryDataSet(
    string Name,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Rows,
    bool Truncated,
    [property: JsonIgnore] string DataSetId,
    [property: JsonIgnore] string SourceId,
    [property: JsonIgnore] string Sql,
    [property: JsonIgnore] IReadOnlySet<string> NumericColumns)
{
    [JsonIgnore]
    public string? RefreshPlan { get; init; }
}
