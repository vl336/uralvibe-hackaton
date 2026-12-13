using System.Globalization;
using System.Text.RegularExpressions;
using HrAssistant.Features.AnalyticsAgent.Exceptions;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;

namespace HrAssistant.Features.AnalyticsAgent.Validation;

internal static class AnalyticsPlanValidator
{
    public const int MinimumEmployees = 5;
    public const string SmallGroup = "Запрос отклонён. После фильтров в каждой группе должно быть не менее 5 сотрудников. Расширьте выборку или уберите разбивку.";

    public static void Validate(AnalyticsPlan plan, SemanticCatalog catalog, AnalyticsAccess access)
    {
        if (!access.IsAllowed || string.IsNullOrWhiteSpace(plan.Metric) ||
            !catalog.Metrics.ContainsKey(plan.Metric) || !AllowsMetric(access, plan.Metric))
        {
            throw new AgentException("Запрошенный показатель недоступен для текущей роли.", 403);
        }

        if (plan.GroupBy is not { Length: <= 5 } || plan.GroupBy.Any(string.IsNullOrWhiteSpace)
            || plan.GroupBy.Distinct().Count() != plan.GroupBy.Length
            || plan.Filters is not { Length: <= 12 } || plan.Filters.Any(f => f is null ||
                string.IsNullOrWhiteSpace(f.Field) || string.IsNullOrWhiteSpace(f.Value)
                || f.Value.Length > 160 || f.Value.Contains('\0')) || plan.Top is < 1 or > 1000)
        {
            throw new SqlValidationException("Проверьте поля группировки, фильтры и число строк.");
        }

        if (plan.ShareCategory is not null && (plan.Metric != "headcount_share"
            || !plan.GroupBy.SequenceEqual(["personnel_category"]) || plan.ShareCategory.Length is 0 or > 160))
            throw new SqlValidationException("Целевая категория допускается только при расчёте доли по категориям.");

        if (plan.EmployeeList)
        {
            ValidateEmployeeList(plan);
        }

        if (!IsDate(plan.StartDate) || !IsDate(plan.EndDate)
            || plan.EndDate is not null && string.CompareOrdinal(plan.StartDate, plan.EndDate) > 0)
        {
            throw new SqlValidationException("Укажите корректные границы периода в формате YYYY-MM-DD.");
        }
    }

    private static void ValidateEmployeeList(AnalyticsPlan plan)
    {
        if (plan.Metric != "headcount" || plan.StartDate is not null || plan.Top is not null ||
            plan.GroupBy.Length == 0 || !plan.ResolveOrganization)
        {
            throw new SqlValidationException("Для списка укажите поля и одну дату среза.");
        }

        if (plan.GroupBy.Any(field => !IsListField(field)) ||
            plan.Filters.Any(filter => !IsListField(filter.Field) && filter.Field != "organization_type"))
        {
            throw new SqlValidationException("Для обезличенного списка доступны только оргструктура, категория персонала, должность, грейд и вид занятости.");
        }
    }

    private static bool IsListField(string field) => field is
        "division" or "enterprise" or "shop" or "unit" or "personnel_category" or "position" or "grade" or "employment_type";

    private static readonly Regex PayMentions = new(
        @"\b(?<excluded>без\s+(?:(?:указания|уч[её]та|вывода)\s+)?|исключая\s+)?"
        + @"(?:зарплат[а-яё]*|оклад[а-яё]*|заработн[а-яё]+\s+плат[а-яё]*|фот)\b",
        RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

    public static void CheckQuestionAccess(AnalyticsAccess access, string question)
    {
        if (AllowsMetric(access, "average_salary") || AllowsMetric(access, "monthly_salary_fund")) return;

        if (PayMentions.Matches(question).Any(match => !match.Groups["excluded"].Success))
        {
            throw new AgentException("Вашей роли недоступны данные об оплате труда.", 403);
        }
    }

    public static bool AllowsMetric(AnalyticsAccess access, string metric) =>
        access.Grants.Count == 0 || access.Grants.Any(grant => grant.AllowedMetrics.Contains(metric));

    private static bool IsDate(string? value) => value is null
        || DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
}
