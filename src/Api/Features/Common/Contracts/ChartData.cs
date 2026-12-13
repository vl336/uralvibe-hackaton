using System.Text.Json;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Api.Features.Common.Contracts;

/// <summary>График результата агента. Идентификатор сохраняется при обновлении отчёта.</summary>
public sealed record ChartResponse(string Id, ChartSpec ChartSpec, ChartData Data);

/// <summary>Строки графика с признаком ограничения объёма результата.</summary>
public sealed record ChartData(
    IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Rows,
    bool Truncated)
{
    internal static ChartData From(QueryDataSet dataSet) => new(dataSet.Rows, dataSet.Truncated);
}
