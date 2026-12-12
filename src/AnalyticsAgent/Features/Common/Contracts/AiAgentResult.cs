using System.Text.Json;

namespace HrAssistant.Features.Common.Contracts;

public sealed record AiAgentResult(
    string Answer,
    bool NeedsClarification,
    string Model,
    IReadOnlyList<QueryDataSet> DataSets)
{
    public IReadOnlyList<string> ExecutedSql { get; init; } = [];
}

public sealed record QueryDataSet(
    string Name,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Rows,
    bool Truncated);
