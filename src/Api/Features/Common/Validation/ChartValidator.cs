using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Api.Features.Common.Validation;

internal static class ChartValidator
{
    public static bool IsValidView(string? view) =>
        view is "bar" or "horizontal-bar" or "line" or "area" or "donut" or "pie";

    public static bool IsValid(ChartSpec spec, QueryDataSet dataSet, bool allowEmpty = false)
    {
        if (spec.Version != 1 || !Enum.IsDefined(spec.Type)
            || spec.Orientation is { } orientation && (spec.Type != ChartType.Bar || !Enum.IsDefined(orientation))
            || string.IsNullOrWhiteSpace(spec.Title) || string.IsNullOrWhiteSpace(spec.CategoryKey)
            || !dataSet.Columns.Contains(spec.CategoryKey) || spec.Series is not { Count: > 0 }
            || !allowEmpty && dataSet.Rows.Count == 0)
        {
            return false;
        }

        var donut = spec.Type == ChartType.Donut;
        if (donut && (dataSet.Truncated || spec.Series.Count != 1))
        {
            return false;
        }

        var keys = new HashSet<string>(StringComparer.Ordinal) { spec.CategoryKey };
        return dataSet.Rows.All(row => IsCategory(row.GetValueOrDefault(spec.CategoryKey)))
            && spec.Series.All(series => series is not null
                && !string.IsNullOrWhiteSpace(series.Label)
                && !string.IsNullOrWhiteSpace(series.DataKey)
                && keys.Add(series.DataKey)
                && dataSet.Columns.Contains(series.DataKey)
                && dataSet.NumericColumns.Contains(series.DataKey)
                && IsNumericSeries(dataSet, series.DataKey, donut));
    }

    private static bool IsCategory(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number
        || value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString());

    private static bool IsNumericSeries(QueryDataSet dataSet, string key, bool donut)
    {
        var total = 0d;
        foreach (var row in dataSet.Rows)
        {
            var value = row.GetValueOrDefault(key);
            if (!donut && value.ValueKind == JsonValueKind.Null)
            {
                continue;
            }

            if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out var number)
                || !double.IsFinite(number) || donut && number < 0)
            {
                return false;
            }

            total += number;
        }

        return !donut || dataSet.Rows.Count == 0 || total > 0 && double.IsFinite(total);
    }
}
