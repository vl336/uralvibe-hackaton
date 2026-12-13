using System.Globalization;
using HrAssistant.Features.AnalyticsAgent.Exceptions;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class AggregateQueryBuilder(AnalyticsPlan plan, AnalyticsAccess access, QueryParameters parameters)
{
    public string Build(int maxRows)
    {
        var metric = plan.Metric;
        var grouped = metric switch
        {
            "average_monthly_headcount" => Average(),
            "turnover_rate" => Turnover(),
            _ => Aggregate(metric, plan.GroupBy)
        };

        // Оконный минимум вычисляется для всех групп до сортировки, TOP и ограничения размера ответа.
        var limit = plan.Top is { } top ? Math.Min(top, maxRows + 1) : maxRows + 1;
        var order = plan.Top is not null ? "value DESC" : plan.GroupBy.Length > 0 ? Names() : "value";
        var details = metric switch
        {
            "average_salary" or "monthly_salary_fund" => ", population AS employees",
            "average_vacancy_close_days" => ", population AS closed",
            "turnover_rate" => ", voluntary_terminations, average_headcount",
            "headcount_share" or "termination_reason_share" or "closed_vacancy_source_share" =>
                ", ROUND(100.0 * value / NULLIF(SUM(value) OVER (), 0), 1) AS share_pct",
            _ => ""
        };
        var showDate = metric is "headcount" or "headcount_share" or "fte" or "average_age"
            or "average_tenure" or "average_salary" or "monthly_salary_fund";
        var date = showDate && !plan.GroupBy.Contains("report_date") ? ", as_of AS report_date" : "";
        var value = metric == "average_monthly_headcount" ? "ROUND(value, 1)" : "value";
        var alias = details.Contains("share_pct", StringComparison.Ordinal) ? "quantity" : metric;
        var result = $"""
            SELECT {Prefix()}{value} AS {alias}{date}{details}, MIN(population) OVER () AS __minimum
            FROM ({grouped}) AS groups_result
            """;
        if (plan.ShareCategory is not null)
            result = $"SELECT * FROM ({result}) WHERE personnel_category = {parameters.Bind(plan.ShareCategory)}";
        return $"{result} ORDER BY {(plan.ShareCategory is null ? order : "personnel_category")} LIMIT {limit}";
    }

    private string Aggregate(string metric, string[] dimensions)
    {
        var asOf = plan.EndDate ?? plan.StartDate;
        var point = asOf is null ? MetricSources.LatestDate : parameters.Bind(asOf);
        var useAssignments = plan.EmployeeList || IsBetweenSnapshots(asOf) || plan.Filters.Select(x => x.Field).Concat(dimensions)
            .Any(x => x is "education" or "age_above" or "age_below" or "city" or "employment_type" or "position");
        var source = MetricSources.Resolve(metric, point, useAssignments);
        var breakdown = new QueryBreakdown(source, parameters);
        if (dimensions.Contains("organization_valid_from") || plan.Filters.Any(x => x.Field == "organization_valid_from"))
        {
            if (metric != "headcount" || !dimensions.Contains("organization_unit"))
            {
                throw new SqlValidationException("Для даты создания нужен разрез organization_unit и метрика headcount.");
            }
            breakdown.IncludeOrganizationVersions();
        }
        if (metric is "average_age" or "average_tenure") breakdown.JoinEmployee();
        if (metric == "voluntary_termination_count") breakdown.JoinReason();

        var predicates = new List<string> { source.Condition, breakdown.Scope(access) };
        if (metric is "monthly_salary_fund" or "average_salary") predicates.Add("f.salary IS NOT NULL");
        predicates.AddRange(plan.Filters.Select(breakdown.Filter));
        AddPeriod(predicates, source, dimensions, point);

        var fields = dimensions.Select(field => $"{breakdown.Field(field)} AS {field}").ToArray();
        var select = fields.Length == 0 ? "" : string.Join(", ", fields) + ", ";
        var group = fields.Length == 0 ? "" : "GROUP BY " + string.Join(", ", Enumerable.Range(1, fields.Length));
        if (dimensions.Contains("organization_unit"))
        {
            group += ", " + breakdown.UnitId;
        }
        var asOfColumn = source.Table is "f_hc_month" or "f_assign" ? $", MAX({source.Date}) AS as_of" : "";
        return $"""
            SELECT {select}{source.Value} AS value, {source.Population} AS population{asOfColumn}
            FROM {breakdown.From}
            WHERE {string.Join(" AND ", predicates)}
            {group}
            """;
    }

    private bool IsBetweenSnapshots(string? asOf)
    {
        if (asOf is null || plan.StartDate is not null && plan.EndDate is not null && plan.StartDate != plan.EndDate)
        {
            return false;
        }

        var date = DateOnly.ParseExact(asOf, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return date.Day != DateTime.DaysInMonth(date.Year, date.Month);
    }

    private void AddPeriod(List<string> predicates, MetricSource source, string[] dimensions, string point)
    {
        if (source.Table == "f_assign")
        {
            if (plan.StartDate is not null && plan.EndDate is not null && plan.StartDate != plan.EndDate)
                throw new SqlValidationException("Для этого показателя укажите одну дату среза.");
            return;
        }

        if (source.Table == "f_hc_month")
        {
            if (plan.StartDate is null && plan.EndDate is null || !dimensions.Any(x => x is "report_date" or "month" or "year"))
            {
                predicates.Add($"f.rep_dt = {point}");
                return;
            }
            if (dimensions.Contains("year") && !dimensions.Contains("month") && !dimensions.Contains("report_date"))
                predicates.Add("substr(f.rep_dt, 6, 5) = '12-31'");
        }
        if (plan.StartDate is not null) predicates.Add($"{source.Date} >= {parameters.Bind(plan.StartDate)}");
        if (plan.EndDate is not null) predicates.Add($"{source.Date} <= {parameters.Bind(plan.EndDate)}");
    }

    private string Average()
    {
        if (plan.StartDate is null || plan.EndDate is null || plan.GroupBy.Contains("report_date"))
            throw new SqlValidationException("Для средней численности нужен период. Для ряда по датам выберите headcount.");

        var monthly = Aggregate("average_monthly_headcount", [.. plan.GroupBy, "report_date"]);
        var group = plan.GroupBy.Length == 0 ? "" : $"GROUP BY {Names()}";
        return $"SELECT {Prefix()}AVG(value) AS value, MIN(population) AS population FROM ({monthly}) AS months {group}";
    }

    private string Turnover()
    {
        var average = Average();
        var departures = Aggregate("voluntary_termination_count", plan.GroupBy);
        var join = plan.GroupBy.Length == 0 ? "ON 1=1" : $"USING ({Names()})";
        return $"""
            SELECT {Prefix()}ROUND(100.0 * n.value / NULLIF(d.value, 0), 1) AS value,
                   MIN(n.population, d.population) AS population, n.value AS voluntary_terminations,
                   ROUND(d.value, 1) AS average_headcount
            FROM ({departures}) n JOIN ({average}) d {join}
            """;
    }

    private string Names() => string.Join(", ", plan.GroupBy);
    private string Prefix() => plan.GroupBy.Length == 0 ? "" : Names() + ", ";
}
