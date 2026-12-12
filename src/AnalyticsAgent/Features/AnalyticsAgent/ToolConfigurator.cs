using HrAssistant.Features.AnalyticsAgent.Constants;
using HrAssistant.Features.AnalyticsAgent.Helpers;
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

        registry.Register(
            "get_sql_instructions",
            "Получить правила SQLite и индекс каталога. Вызови вместе с нужными схемами и метриками в первом раунде.",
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
            "Задать один уточняющий вопрос, если неясны показатель, период, группа сотрудников и так далее",
            RequestClarificationTool.Execute);
        registry.Register(
            "get_chart_instructions",
            "Получить инструкцию по выбору графика, JSON-описанию и оформлению в Recharts. " +
            "Используй, когда пользователь просит график или данные уместно представить в виде графика.",
            static () => new { instructions = ChartInstructions.Recharts });
        return registry;
    }
}
