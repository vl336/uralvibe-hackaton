using HrAssistant.Features.AnalyticsAgent.Exceptions;
using HrAssistant.Features.AnalyticsAgent.Models;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class MetricSources
{
    private const string Employees = "COUNT(DISTINCT f.emp_id)";
    internal const string LatestDate = "(SELECT MAX(rep_dt) FROM f_hc_month)";

    public static bool RequiresPeriod(string metric, string[]? fields) => metric is
        "average_monthly_headcount" or "turnover_rate" or "hire_count" or "termination_count" or
        "transfer_count" or "promoted_employee_count" or "voluntary_termination_count" or "termination_reason_share" or
        "closed_vacancy_count" or "average_vacancy_close_days" or "closed_vacancy_source_share" ||
        fields?.Any(field => field is "year" or "month" or "report_date") == true;

    public static MetricSource Resolve(string metric, string date, bool useAssignments) => metric switch
    {
        "headcount" or "headcount_share" when useAssignments => Assignment(Employees, date),
        "fte" when useAssignments => Assignment("SUM(f.rate)", date),
        "headcount" or "headcount_share" or "average_monthly_headcount" => Snapshot("SUM(f.hc)"),
        "fte" => Snapshot("SUM(f.fte)"),
        "average_salary" => Assignment("ROUND(AVG(f.salary))", date),
        "monthly_salary_fund" => Assignment("ROUND(SUM(f.salary * f.rate))", date),
        "average_age" => Assignment($"ROUND(AVG({YearsSince("birth_dt", date)}), 1)", date),
        "average_tenure" => Assignment($"ROUND(AVG({YearsSince("hire_dt", date)}), 1)", date),
        "hire_count" => Movement("HIRE"),
        "termination_count" or "termination_reason_share" => Movement("TERM"),
        "voluntary_termination_count" => Movement("TERM", " AND reason.is_vol = 1"),
        "transfer_count" => Movement("TRANSFER"),
        "promoted_employee_count" => Movement("PROMO") with { Value = Employees },
        "open_vacancy_count" => Vacancy("COUNT(*)", "OPEN"),
        "closed_vacancy_count" or "closed_vacancy_source_share" => Vacancy("COUNT(*)", "CLOSED"),
        "average_vacancy_close_days" => Vacancy("ROUND(AVG(f.days_to_close), 1)", "CLOSED"),
        _ => throw new SqlValidationException("Этот показатель не поддерживает выбранный расчёт.")
    };

    internal static string YearsSince(string column, string date) =>
        $"((julianday({date}) - julianday(emp.{column})) / 365.25)";

    private static MetricSource Snapshot(string value) =>
        new("f_hc_month", value, "SUM(f.hc)", "f.rep_dt", "1");

    private static MetricSource Assignment(string value, string date) =>
        new("f_assign", value, Employees, date, $"f.dt_beg <= {date} AND f.dt_end >= {date}");

    private static MetricSource Movement(string type, string extra = "") =>
        new("f_move", "COUNT(*)", Employees, "f.mv_dt", $"f.mv_type = '{type}'{extra}",
            type == "TERM" ? "f.ou_from" : "f.ou_to");

    private static MetricSource Vacancy(string value, string status) =>
        new("f_vacancy", value, "COUNT(DISTINCT f.vac_id)", status == "OPEN" ? "f.open_dt" : "f.close_dt",
            $"f.status = '{status}'");
}
