using HrAssistant.Api.Features.Common.Validation;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Reports.Contracts;
using HrAssistant.Features.Reports.Services;

namespace HrAssistant.Features.Reports.Validation;

internal static class ChartLayoutValidator
{
    public static void Validate(ReportViewConfig? config, ReportSnapshot? snapshot)
    {
        if (config is null || (config.ChartOrder is null && config.FullWidthChartIds is null && config.ChartViews is null))
        {
            return;
        }

        var ids = ReportSnapshotMapper.ReadChartIds(snapshot);
        if (config.ChartOrder is { } order && (order.Count != ids.Count || !IsUniqueSubset(order, ids)))
        {
            throw new ArgumentException("Укажите все графики текущего результата ровно по одному разу.");
        }

        if (config.FullWidthChartIds is { } wide && !IsUniqueSubset(wide, ids))
        {
            throw new ArgumentException("Для отображения на всю ширину укажите графики текущего результата без повторов.");
        }

        if (config.ChartViews is { } views)
        {
            IReadOnlyList<string> viewIds = ids.Count == 0 && snapshot is not null ? [snapshot.ReportId] : ids;
            if (views.Keys.Any(id => !viewIds.Contains(id, StringComparer.Ordinal))
                || views.Values.Any(view => !ChartValidator.IsValidView(view)))
            {
                throw new ArgumentException("Укажите допустимые типы для графиков текущего результата.");
            }
        }
    }

    private static bool IsUniqueSubset(IReadOnlyList<string> selected, IReadOnlyList<string> available)
    {
        var unique = selected.ToHashSet(StringComparer.Ordinal);
        return unique.Count == selected.Count && unique.IsSubsetOf(available);
    }
}
