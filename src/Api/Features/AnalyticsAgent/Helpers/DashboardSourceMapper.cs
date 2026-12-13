using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Validation;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class DashboardSourceMapper
{
    public static IEnumerable<DashboardBinding> Bind(ConversationEntry entry)
    {
        var result = entry.Result;
        var answer = entry.Answer;
        CachedDataSet[] sets = result.DashboardDataJson is { } json
            ? JsonSerializer.Deserialize<CachedDataSet[]>(json, JsonSerializerOptions.Web) ?? []
            : [];
        var specs = new Dictionary<string, ChartSpec>();
        foreach (var chart in result.ResultCharts.OrderBy(chart => chart.Position).ThenBy(chart => chart.Id))
        {
            var spec = ChartSpecReader.Read(chart.ChartSpec);
            answer = answer.Replace($"График «{spec.Title}».", "", StringComparison.Ordinal);
            var data = sets.FirstOrDefault(set => set.DataSetId == chart.DataSetId);
            if (data is null) continue;

            specs.TryAdd(data.DataSetId, spec);
            yield return new DashboardBinding(new DashboardSource(
                $"{result.Id}:chart:{chart.Id}", result.Id, entry.Question, spec.Title, "chart",
                spec, data.Columns, data.Rows, data.Truncated), data);
        }

        for (var index = 0; index < sets.Length; index++)
        {
            var data = sets[index];
            var spec = specs.GetValueOrDefault(data.DataSetId);
            yield return new DashboardBinding(new DashboardSource(
                $"{result.Id}:table:{index}", result.Id, entry.Question, spec?.Title ?? data.Name, "table",
                Columns: data.Columns, Rows: data.Rows, Truncated: data.Truncated), data);
            foreach (var kpi in Indicators(entry, data, index, spec)) yield return kpi;
        }

        foreach (var block in DashboardAnswerParser.Parse(entry, answer, sets)) yield return new DashboardBinding(block);
    }

    private static IEnumerable<DashboardBinding> Indicators(
        ConversationEntry entry, CachedDataSet data, int index, ChartSpec? spec)
    {
        if (data.Rows.Count != 1 || data.Truncated) yield break;

        for (var i = 0; i < data.Columns.Count; i++)
        {
            var key = data.Columns[i];
            var value = data.Rows[0].GetValueOrDefault(key);
            if (key == spec?.CategoryKey || key is "year" or "month" or "quarter" || value.ValueKind != JsonValueKind.Number)
            {
                continue;
            }

            var series = spec?.Series.FirstOrDefault(series => series.DataKey == key);
            var title = series?.Label ?? (key switch
            {
                "cnt" or "count" => "Количество",
                "headcount" => "Численность",
                _ => key.Replace('_', ' ')
            });
            yield return new DashboardBinding(new DashboardSource(
                $"{entry.ResultId}:kpi:{index}:{i}", entry.ResultId, entry.Question, title, "kpi",
                Value: value.GetRawText(), Unit: series?.Unit), data, key);
        }
    }

    public static DashboardSource Refresh(DashboardBinding binding, QueryDataSet data)
    {
        var source = binding.Source;
        if (binding.ValueColumn is { } key)
        {
            if (data.Rows.Count == 1 && !data.Truncated
                && data.Rows[0].GetValueOrDefault(key) is { ValueKind: JsonValueKind.Number } value)
            {
                return source with { Value = value.GetRawText() };
            }
        }
        else if (source.ChartSpec is { } chart
            ? ChartValidator.IsValid(chart, data, allowEmpty: true)
            : source.Columns is { } columns && columns.Count == data.Columns.Count && columns.All(data.Columns.Contains))
        {
            return source with { Rows = data.Rows, Truncated = data.Truncated };
        }

        throw new AgentException($"Обновлённые данные не подходят для блока «{source.Title}».", 409);
    }
}
