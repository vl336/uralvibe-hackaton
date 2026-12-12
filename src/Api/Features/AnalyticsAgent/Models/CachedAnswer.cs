using System.Text.Json;
using System.Text.Json.Serialization;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record CachedRun(string Key, string RunId, CachedAnswer Answer);

internal sealed record CachedAnswer(
    string Answer, string Model, IReadOnlyList<string> ExecutedSql, IReadOnlyList<CachedDataSet> DataSets)
{
    [JsonIgnore]
    public bool IsUsable => !string.IsNullOrWhiteSpace(Answer) && DataSets.Count > 0
        && DataSets.All(data => data is not null && !string.IsNullOrWhiteSpace(data.DataSetId)
            && data.Rows.All(row => row is not null) && data.Columns.All(column => !string.IsNullOrWhiteSpace(column)));

    public static CachedAnswer From(AiAgentResult result) =>
        new(result.Answer, result.Model, result.ExecutedSql, result.DataSets.Select(CachedDataSet.From).ToArray());

    public AiAgentResult ToResult() =>
        new(Answer, false, Model, DataSets.Select(data => data.ToDataSet()).ToArray()) { ExecutedSql = this.ExecutedSql };
}

// В публичном JSON QueryDataSet служебные поля скрыты. Для повторной привязки графиков нужен полный набор.
internal sealed record CachedDataSet(
    string Name,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Rows,
    bool Truncated,
    string DataSetId,
    string SourceId,
    string Sql,
    string[] NumericColumns,
    string? RefreshPlan)
{
    public static CachedDataSet From(QueryDataSet data) =>
        new(data.Name, data.Columns, data.Rows, data.Truncated, data.DataSetId, data.SourceId,
            data.Sql, [.. data.NumericColumns], data.RefreshPlan);

    public QueryDataSet ToDataSet() =>
        new(Name, Columns, Rows, Truncated, DataSetId, SourceId, Sql, NumericColumns.ToHashSet(StringComparer.Ordinal))
        {
            RefreshPlan = this.RefreshPlan
        };
}
