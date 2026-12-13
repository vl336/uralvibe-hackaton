using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal sealed class TypicalAnalyticsTools(SqlQueryExecutor executor, SemanticCatalog catalog, TimeProvider clock)
{
    public Task<ToolExecutionResult> EmployeeList(
        [Description("До 5 полей: division, enterprise, shop, unit, personnel_category, position, grade, employment_type. Если не выбраны, передай [].")]
        string[] fields, TypicalFilter[] filters, DateOnly? as_of, ToolExecutionContext context, CancellationToken token)
    {
        if (fields is not { Length: > 0 })
        {
            return Task.FromResult(Clarify(
                "Какие поля показать в обезличенном списке сотрудников?",
                ["Цех и категория персонала", "Предприятие и категория персонала", "Должность", "Категория персонала и грейд"]));
        }

        return Run("headcount", fields, filters, null, as_of, null, TypicalPresentation.Table, context, token,
            employeeList: true);
    }

    public Task<ToolExecutionResult> Workforce(WorkforceMeasure measure, WorkforceBreakdown breakdown,
        TypicalFilter[] filters, DateOnly? start, DateOnly? end, int? top, TypicalPresentation presentation,
        ToolExecutionContext context, CancellationToken token)
    {
        if (context.Period is { IsYearRange: true } && measure == WorkforceMeasure.Headcount && breakdown == WorkforceBreakdown.Total
            && (start is null && end is null || start.HasValue && end.HasValue && start != end))
        {
            breakdown = WorkforceBreakdown.YearEnds;
        }

        string[] groups = breakdown switch
        {
            WorkforceBreakdown.Total => [],
            WorkforceBreakdown.Monthly => ["report_date"],
            WorkforceBreakdown.YearEnds => ["year"],
            WorkforceBreakdown.Grade => ["grade"],
            WorkforceBreakdown.PersonnelCategory => ["personnel_category"],
            WorkforceBreakdown.Units => ["enterprise", "shop", "organization_unit"],
            _ => throw new ArgumentException("Неизвестный разрез.", "arguments")
        };
        var metric = Key(measure);
        if (!MetricSources.RequiresPeriod(metric, groups) && start.HasValue && end.HasValue && start != end)
        {
            return Failure("Для среза укажите одну дату, для динамики выберите Monthly или YearEnds.");
        }

        if (measure == WorkforceMeasure.HeadcountShare && breakdown != WorkforceBreakdown.PersonnelCategory)
            return Failure("Для доли категории выберите разбивку PersonnelCategory.");
        if (measure == WorkforceMeasure.AverageMonthlyHeadcount && breakdown is WorkforceBreakdown.Monthly or WorkforceBreakdown.YearEnds)
            return Failure("Для ряда снимков выберите Headcount.");
        return Run(metric, groups, filters, start, end, top, presentation, context, token,
            units: breakdown == WorkforceBreakdown.Units);
    }

    public Task<ToolExecutionResult> Movements(MovementMeasure measure, TypicalFilter[] filters,
        DateOnly? start, DateOnly? end, TypicalPresentation presentation, ToolExecutionContext context, CancellationToken token) =>
        Run(Key(measure), measure == MovementMeasure.TerminationReasonShare ? ["termination_reason"] : [],
            filters, start, end, null, presentation, context, token);

    public Task<ToolExecutionResult> Turnover(TypicalFilter[] filters, bool whole_company,
        DateOnly? start, DateOnly? end, TypicalPresentation presentation, ToolExecutionContext context, CancellationToken token)
    {
        var scoped = filters?.Any(f => f?.Field is TypicalFilterField.Division or TypicalFilterField.Enterprise
            or TypicalFilterField.Shop or TypicalFilterField.Unit) == true;
        if (!scoped && !whole_company)
        {
            var scope = context.Access.AllOrganizations ? "Вся компания" : "Все доступные подразделения";
            return Task.FromResult(context.Period is null && (start is null || end is null)
                ? ClarifyPeriod(scope)
                : Clarify("По какому предприятию или подразделению рассчитать текучесть?", [scope]));
        }
        if (scoped && whole_company) return Failure("Выберите либо организационный фильтр, либо всю компанию.");
        return Run("turnover_rate", [], filters, start, end, null, presentation, context, token);
    }

    public Task<ToolExecutionResult> Compensation(PayMeasure measure, TypicalFilter[] filters, DateOnly? as_of,
        bool by_grade, TypicalPresentation presentation, ToolExecutionContext context, CancellationToken token) =>
        Run(Key(measure), by_grade ? ["grade"] : [], filters, null, as_of, null, presentation, context, token);

    public Task<ToolExecutionResult> Vacancies(VacancyMeasure measure, TypicalFilter[] filters, bool by_enterprise,
        DateOnly? start, DateOnly? end, TypicalPresentation presentation, ToolExecutionContext context, CancellationToken token)
    {
        if (measure == VacancyMeasure.OpenVacancyCount && (start.HasValue || end.HasValue))
            return Failure("OpenVacancyCount показывает текущие открытые вакансии.");
        string[] groups = measure == VacancyMeasure.ClosedVacancySourceShare ? ["vacancy_source"] : [];
        if (by_enterprise && groups.Length > 0) return Failure("Для разреза сразу по предприятию и источнику используйте общий инструмент.");
        return Run(Key(measure), by_enterprise ? ["enterprise"] : groups, filters, start, end, null, presentation, context, token);
    }

    private async Task<ToolExecutionResult> Run(string metric, string[] groups, TypicalFilter[]? filters,
        DateOnly? start, DateOnly? end, int? top, TypicalPresentation presentation, ToolExecutionContext context,
        CancellationToken token, bool units = false, bool employeeList = false)
    {
        if (!employeeList && MetricSources.RequiresPeriod(metric, groups))
        {
            start ??= context.Period?.Start;
            end ??= context.Period?.End;
            if (start is null || end is null) return ClarifyPeriod();
        }

        if (!Enum.IsDefined(presentation)) return ToolExecutionResult.Failure("Неизвестный формат ответа.");
        if (filters is null || filters.Length > 12 || filters.Any(f => f is null || !Enum.IsDefined(f.Field)
            || string.IsNullOrWhiteSpace(f.Value) || f.Value.Length > 160))
            return ToolExecutionResult.Failure("Проверьте фильтры типового запроса.");

        var conditions = new List<AnalyticsFilter>();
        string? shareCategory = null;
        foreach (var filter in filters)
        {
            var value = filter.Value.Trim();
            if (filter.Field == TypicalFilterField.Enterprise && catalog.Dimensions.TryGetValue("enterprise", out var enterprise)
                && enterprise["aliases"] is JsonObject aliases)
                value = aliases.FirstOrDefault(a => a.Key.Equals(value, StringComparison.OrdinalIgnoreCase)
                    || a.Value is JsonArray terms && terms.GetValues<string>().Contains(value, StringComparer.OrdinalIgnoreCase)).Key ?? value;

            if (metric == "headcount_share" && filter.Field == TypicalFilterField.PersonnelCategory)
            {
                if (shareCategory is not null || !catalog.Tables.TryGetValue("d_cat", out var categories)
                    || categories["dictionary"]?["values"]?[value]?.GetValue<string>() is not { } label)
                    return ToolExecutionResult.Failure("Укажите один известный код категории для доли.");
                shareCategory = label;
            }
            else conditions.Add(new(Key(filter.Field), value));
        }
        if (units) conditions.Add(new("organization_level", "4"));
        var plan = new AnalyticsPlan(metric, groups, conditions.ToArray(), Iso(start), Iso(end), top)
        {
            ShareCategory = shareCategory, ResolveOrganization = true, EmployeeList = employeeList
        };
        var result = await executor.ExecuteAsync(plan, context, token);
        if (result.Clarification is { } clarification) return ToolExecutionResult.Clarify(clarification);
        if (result.DataSet is not { } data) return ToolExecutionResult.Failure(result.Error ?? "Нет результата запроса.");
        context.ExecutedSql.Add(data.Sql);
        if (context.ChartInstructionsRequested) presentation = TypicalPresentation.Continue;
        return new ToolExecutionResult(new { dataSetId = data.DataSetId, data }, data,
            DirectAnswer: TypicalAnswer.Format(plan, data, presentation));
    }

    private static string Key<T>(T value) where T : struct, Enum =>
        Enum.IsDefined(value) ? JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString()) : throw new ArgumentException("Неизвестный показатель.", "arguments");
    private static string? Iso(DateOnly? date) => date?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    private static Task<ToolExecutionResult> Failure(string error) => Task.FromResult(ToolExecutionResult.Failure(error));
    private ToolExecutionResult ClarifyPeriod(string? scope = null)
    {
        var question = scope is null
            ? "За какой период нужен расчёт?"
            : "За какой период и по какому предприятию или подразделению рассчитать текучесть?";
        var year = clock.GetUtcNow().Year;
        var options = Enumerable.Range(1, 3)
            .Select(offset => scope is null ? $"За {year - offset} год" : $"{scope} за {year - offset} год")
            .ToArray();
        return Clarify(question, options);
    }

    private static ToolExecutionResult Clarify(string question, string[] options) =>
        ToolExecutionResult.Clarify(Clarification.Create(question, options));
}
