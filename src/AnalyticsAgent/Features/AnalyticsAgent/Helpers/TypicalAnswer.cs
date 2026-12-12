using System.Globalization;
using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class TypicalAnswer
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly Dictionary<string, string> Labels = new()
    {
        ["headcount"] = "Численность, чел.", ["average_monthly_headcount"] = "Среднесписочная численность, чел.",
        ["headcount_share"] = "Доля сотрудников", ["average_age"] = "Средний возраст, лет",
        ["hire_count"] = "Приёмы", ["termination_count"] = "Увольнения", ["transfer_count"] = "Переводы",
        ["promoted_employee_count"] = "Получили повышение, чел.", ["termination_reason_share"] = "Причины увольнения",
        ["turnover_rate"] = "Текучесть, %", ["voluntary_terminations"] = "Добровольные увольнения",
        ["average_headcount"] = "Среднесписочная численность, чел.", ["average_salary"] = "Средний оклад, руб.",
        ["monthly_salary_fund"] = "Месячный фонд окладов, руб.", ["employees"] = "Сотрудники, чел.",
        ["open_vacancy_count"] = "Открытые вакансии", ["closed_vacancy_count"] = "Закрытые вакансии",
        ["average_vacancy_close_days"] = "Среднее время закрытия, дней", ["closed"] = "Закрыто вакансий",
        ["closed_vacancy_source_share"] = "Источники закрытия вакансий", ["quantity"] = "Количество",
        ["share_pct"] = "Доля, %", ["report_date"] = "Дата снимка", ["year"] = "Год", ["grade"] = "Грейд",
        ["personnel_category"] = "Категория", ["vacancy_source"] = "Источник", ["termination_reason"] = "Причина",
        ["enterprise"] = "Предприятие", ["shop"] = "Цех", ["organization_unit"] = "Участок",
        ["division"] = "Дивизион", ["unit"] = "Подразделение", ["position"] = "Должность",
        ["employment_type"] = "Вид занятости"
    };

    public static string? Format(AnalyticsPlan plan, QueryDataSet data, TypicalPresentation presentation)
    {
        if (plan.EmployeeList)
        {
            var date = plan.EndDate is null ? "последний доступный срез" : $"на {plan.EndDate}";
            var notice = data.Truncated ? $" Показана часть списка ({data.Rows.Count} строк). Уточните фильтры для более узкой выборки." : "";
            return Table($"Обезличенный список сотрудников ({date}).{notice}", data.Columns, data);
        }

        if (presentation == TypicalPresentation.Continue || data.Truncated) return null;
        if (data.Rows.Count == 0) return "За выбранный период данных нет.";
        var title = Labels[plan.Metric];
        var period = (plan.StartDate, plan.EndDate) switch
        {
            ({ } start, { } end) when start != end => $" за период {start} — {end}",
            _ when data.Rows[0].TryGetValue("report_date", out var date) && !plan.GroupBy.Contains("report_date") => $" на {date}",
            _ => ""
        };
        if (presentation == TypicalPresentation.Chart)
        {
            if (plan.GroupBy is not [var category]) return null;
            var seriesKey = data.Columns.Contains("quantity") ? "quantity" : plan.Metric;
            var type = category is "year" or "report_date" ? "line" : "bar";
            var spec = new Dictionary<string, object>
            {
                ["version"] = 1, ["type"] = type, ["title"] = title + period, ["categoryKey"] = category,
                ["series"] = new[] { new { dataKey = seriesKey, label = Labels[seriesKey] } }
            };
            if (type == "bar") spec["orientation"] = "vertical";
            var json = JsonSerializer.Serialize(new { dataSetId = data.DataSetId, suggestedReportTitle = title, chartSpec = spec });
            return "```recharts\n" + json + "\n```";
        }

        var columns = data.Columns.Where(c => c != "report_date" || plan.GroupBy.Contains(c)).ToArray();
        if (presentation == TypicalPresentation.Auto && data.Rows.Count == 1
            && (plan.GroupBy.Length == 0 || plan.ShareCategory is not null))
        {
            var row = data.Rows[0];
            if (plan.ShareCategory is { } category)
                return $"Доля категории «{category}»{period} — {Cell(row["share_pct"])} %.";
            return string.Join(". ", columns.Select(c => $"{Labels[c]}{(c == plan.Metric ? period : "")} — {Cell(row[c])}")) + ".";
        }
        return Table(title + period, columns, data);
    }

    private static string Table(string title, IReadOnlyList<string> columns, QueryDataSet data)
    {
        var lines = new List<string> { title, "", TableRow(columns.Select(c => Labels[c])),
            TableRow(columns.Select(_ => "---")) };
        lines.AddRange(data.Rows.Select(row => TableRow(columns.Select(c => Cell(row[c])))));
        return string.Join("\n", lines);
    }

    private static string Cell(JsonElement cell) => cell.ValueKind switch
    {
        JsonValueKind.Null => "нет данных",
        JsonValueKind.Number when cell.TryGetDecimal(out var number) => number.ToString("0.##", Russian),
        _ => cell.ToString()
    };

    private static string TableRow(IEnumerable<string> cells) =>
        "| " + string.Join(" | ", cells.Select(c => c.Replace("\\", "\\\\").Replace("|", "\\|").ReplaceLineEndings(" "))) + " |";
}
