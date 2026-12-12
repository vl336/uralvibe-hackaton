using System.Text.Json;
using HrAssistant.Features.DeterministicSql.Models;
using HrAssistant.Features.DeterministicSql.Services;

namespace HrAssistant.Features.DeterministicSql.Validation;

internal sealed class AnalyticalQueryValidator(SemanticModel model)
{
    public ValidatedQuery Validate(AnalyticalQuery request)
    {
        var ids = request.Metrics ?? [];
        var groups = request.Dimensions ?? [];
        var filters = request.Filters ?? [];
        var order = request.OrderBy ?? [];
        if (ids.Length is < 1 or > 3 || !ValidIds(ids) || groups.Length > 2 || !ValidIds(groups)
            || filters.Length > 5 || filters.Any(filter => filter is null)
            || order.Length > 3 || order.Any(item => item is null) || request.Limit is < 1 or > 500)
        {
            throw Error("invalid_query", "Проверьте набор метрик, измерений, фильтров, сортировку и лимит 1–500.");
        }

        var metrics = ids.Select(model.Metric).ToArray();
        var dependencies = ResolveDependencies(metrics);
        var dimensions = groups.Select(model.Dimension).ToArray();
        var filterDimensions = filters.Select(filter => model.Dimension(filter.Dimension ?? "")).ToArray();
        foreach (var metric in dependencies)
        {
            if (dimensions.Concat(filterDimensions).Any(dimension => !metric.Dimensions.Contains(dimension.Id)))
            {
                throw Error("incompatible_dimension", $"Для метрики «{metric.Id}» задано несовместимое измерение.");
            }
        }

        var isHeadcount = metrics.Any(metric => metric.Strategy == MetricStrategy.SnapshotOrAssignment);
        if (isHeadcount && metrics.Length != 1)
        {
            throw Error("incompatible_metrics", "Снимок численности и метрики за период требуют отдельных запросов.");
        }

        ValidateTime(request.Time, isHeadcount);
        var hasOrgFilter = filterDimensions.Any(dimension => dimension.IsOrganization);
        if (request.Scope is { } scope && (!Enum.IsDefined(scope) || (scope == OrganizationScope.Filtered) != hasOrgFilter))
        {
            throw Error("invalid_scope", "Периметр должен соответствовать фильтрам подразделений.");
        }

        if (metrics.Any(metric => metric.Strategy == MetricStrategy.Ratio) && request.Scope is null)
        {
            throw Error("clarify_scope", "Уточните организационный периметр текучести.");
        }

        var sortable = ids.Concat(groups).Concat(request.Time.Mode == TimeMode.Monthly ? ["report_date"] : [])
            .ToHashSet(StringComparer.Ordinal);
        if (order.Any(item => !sortable.Contains(item.Field) || !Enum.IsDefined(item.Direction))
            || !ValidIds(order.Select(item => item.Field).ToArray()))
        {
            throw Error("invalid_order", "Сортировать можно только по полям результата.");
        }

        return new ValidatedQuery(request, metrics, dependencies, dimensions,
            filters.Zip(filterDimensions, ReadFilter).ToArray());
    }

    private MetricDefinition[] ResolveDependencies(MetricDefinition[] metrics)
    {
        var done = new Dictionary<string, MetricDefinition>(StringComparer.Ordinal);
        var inProgress = new HashSet<string>(StringComparer.Ordinal);
        foreach (var metric in metrics)
        {
            Visit(metric);
        }

        return done.Values.ToArray();

        void Visit(MetricDefinition metric)
        {
            if (done.ContainsKey(metric.Id)) return;
            if (!inProgress.Add(metric.Id)) throw new InvalidDataException("Цикл в зависимостях метрик.");
            foreach (var dependency in metric.Dependencies)
            {
                Visit(model.Metric(dependency));
            }

            if (metric.Ratio is { } ratio
                && (!metric.Dependencies.ToHashSet(StringComparer.Ordinal).SetEquals([ratio.Numerator, ratio.Denominator])
                    || done[ratio.Numerator].Strategy != MetricStrategy.CountEvents
                    || done[ratio.Denominator].Strategy != MetricStrategy.AverageSnapshots))
            {
                throw new InvalidDataException("Зависимости текучести не совпадают с её правилом расчёта.");
            }

            inProgress.Remove(metric.Id);
            done.Add(metric.Id, metric);
        }
    }

    private ValidatedFilter ReadFilter(QueryFilter filter, DimensionDefinition dimension)
    {
        var values = filter.Values ?? [];
        if (!Enum.IsDefined(filter.Operator) || values.Length is < 1 or > 20
            || filter.Operator == FilterOperator.Eq && values.Length != 1)
        {
            throw Error("invalid_filter", "Для eq укажите одно значение, для in — от одного до двадцати.");
        }

        var matchName = dimension.Id == "enterprise" && values.All(value => value.ValueKind == JsonValueKind.String);
        var useText = matchName || !dimension.IsOrganization;
        return new ValidatedFilter(matchName ? dimension.Label : dimension.Key, values.Select(value =>
        {
            if (useText && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 and <= 200 } text
                && !string.IsNullOrWhiteSpace(text))
            {
                return (object)(matchName ? model.EnterpriseName(text) : text);
            }

            if (!useText && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var id) && id > 0)
            {
                return id;
            }

            throw Error("invalid_filter_value", $"Недопустимый тип значения для «{dimension.Id}».");
        }).ToArray());
    }

    private static void ValidateTime(QueryTime? time, bool isHeadcount)
    {
        if (time is null || !Enum.IsDefined(time.Mode)) throw Error("clarify_time", "Уточните дату или период.");
        if (isHeadcount && time.Mode == TimeMode.LatestSnapshot && time is { From: null, To: null }) return;
        if (isHeadcount && time.Mode == TimeMode.OnDate && time is { From: not null, To: null }) return;
        if (time.Mode == (isHeadcount ? TimeMode.Monthly : TimeMode.Period)
            && time.From is { } from && time.To is { } to && from <= to && from.Day == 1
            && to.Day == DateTime.DaysInMonth(to.Year, to.Month) && Months(from, to) <= 120) return;

        throw Error("invalid_period", "Для динамики и метрик периода задайте до 120 полных календарных месяцев.");
    }

    public static int Months(DateOnly from, DateOnly to) => (to.Year - from.Year) * 12 + to.Month - from.Month + 1;

    private static bool ValidIds(string[] values) => values.All(value => !string.IsNullOrWhiteSpace(value))
        && values.Distinct(StringComparer.Ordinal).Count() == values.Length;

    private static AnalyticalQueryException Error(string code, string message) => new(code, message);
}
