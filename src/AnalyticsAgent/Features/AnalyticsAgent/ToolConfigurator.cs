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

        registry.Register(
            "get_sql_instructions",
            "Получить правила SQLite и индекс каталога. Вызови вместе с нужными схемами и метриками в первом раунде.",
            semantics.GetSqlInstructions);
        registry.Register(
            "get_table_schema",
            $"Получить колонки и ключи одного источника. Выбери только необходимые таблицы.\n{string.Join("\n", sources)}",
            semantics.GetTableSchema);
        registry.Register(
            "get_metric",
            "Формула, фильтры, источники и правила вместе с прямыми зависимостями. " +
            $"Доступные ID — {string.Join(", ", metrics)}.",
            semantics.GetMetric);
        registry.Register(
            "get_dimension",
            "Синонимы, коды и правила вычисления одного разреза или фильтра. " +
            $"Доступные ID — {string.Join(", ", catalog.Dimensions.Keys)}.",
            semantics.GetDimension);
        registry.Register(
            "get_relationships",
            "Получить ключи и условия JOIN только между перечисленными источниками за один вызов.",
            semantics.GetRelationships);
        registry.Register(
            "query_analytics",
            "Выполнить один SELECT по источникам, полученным через get_table_schema в этом запросе.",
            services.GetRequiredService<QueryAnalyticsTool>().ExecuteAsync,
            requiresSchema: true);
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
