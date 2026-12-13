using HrAssistant.Features.AnalyticsAgent.Constants;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace HrAssistant.Features.AnalyticsAgent;

internal static class ToolConfigurator
{
    public static ToolRegistry CreateRegistry(IServiceProvider services)
    {
        var registry = new ToolRegistry();
        var semantics = services.GetRequiredService<SemanticTools>();
        var catalog = services.GetRequiredService<SemanticCatalog>();
        var sources = catalog.Tables.Values.Select(table =>
            $"{table.Text("physical_name")} — {table["tool_hint"] ?? table["business_name"]}");
        var metrics = catalog.Metrics.Select(metric =>
            metric.Value["tool_hint"] is { } hint ? $"{metric.Key} ({hint})" : metric.Key);
        var dimensions = catalog.Dimensions
            .Where(item => item.Value["dictionary_entity"] is not null || item.Value["derived_from"] is not null)
            .Select(item => item.Key);

        var typical = services.GetRequiredService<TypicalAnalyticsTools>();
        registry.Register("get_employee_list",
            "Обезличенный список сотрудников на дату as_of (null — последний срез). Одна строка на человека. Без выбора полей передай fields=[] для уточнения.", typical.EmployeeList);
        registry.Register("get_workforce",
            "Численность, доля категории, возраст, ССЧ, динамика и топ участков. Для доли фильтр PersonnelCategory задаёт числитель. Monthly — снимки по месяцам, YearEnds — на конец каждого года. На текущую дату start/end=null.", typical.Workforce);
        registry.Register("get_movements",
            "Приёмы, увольнения, переводы, повышенные сотрудники или причины увольнений с долями за период.", typical.Movements);
        registry.Register("get_turnover",
            "Текучесть, добровольные увольнения и ССЧ за период. whole_company=true только если пользователь указал всю компанию.", typical.Turnover);
        registry.Register("get_compensation",
            "Средний оклад или месячный фонд окладов на дату (as_of=null — последний снимок), в том числе по грейдам.", typical.Compensation);
        registry.Register("get_vacancies",
            "Число открытых сейчас, число закрытых, сроки и источники закрытия вакансий за период.", typical.Vacancies);
        registry.Register(
            "get_sql_instructions",
            "Открыть полный каталог для нестандартного вопроса: правила SQLite, таблицы и метрики.",
            semantics.GetSqlInstructions);
        registry.Register(
            "get_table_schema",
            $"Получить колонки и ключи одного источника. Выбери только необходимые таблицы.\n{string.Join("\n", sources)}",
            semantics.GetTableSchema, catalogDetails: true);
        registry.Register(
            "get_metric",
            "Формула, фильтры, источники и правила вместе с прямыми зависимостями. " +
            $"Доступные ID — {string.Join(", ", metrics)}.",
            semantics.GetMetric, catalogDetails: true);
        registry.Register(
            "get_dimension",
            "Расшифровать код, сокращение или вычисляемый разрез. Для дат и полных названий достаточно схемы. " +
            $"Справочники и вычисления — {string.Join(", ", dimensions)}. Все ID есть в get_sql_instructions.",
            semantics.GetDimension, catalogDetails: true);
        registry.Register(
            "get_relationships",
            "Получить ключи и условия JOIN только между перечисленными источниками за один вызов.",
            semantics.GetRelationships, catalogDetails: true);
        registry.Register(
            "query_analytics",
            "Рассчитать агрегат по метрике и разрезам. Правила в get_sql_instructions.",
            services.GetRequiredService<QueryAnalyticsTool>().ExecuteAsync);
        registry.Register(
            "request_clarification",
            "Спросить только о недостающих условиях и предложить кнопки. Если указан диапазон лет, период уже известен.",
            RequestClarificationTool.Execute);
        registry.Register(
            "get_chart_instructions",
            "Получить инструкцию по выбору графика, JSON-описанию и оформлению в Recharts. " +
            "Вызови один раз для нескольких графиков или нестандартного графика.",
            static (ToolExecutionContext context) =>
            {
                context.ChartInstructionsRequested = true;
                return new { instructions = ChartInstructions.Recharts };
            });
        return registry;
    }
}
