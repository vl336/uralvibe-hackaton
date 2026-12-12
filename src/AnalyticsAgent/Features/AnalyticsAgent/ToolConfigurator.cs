using HrAssistant.Features.AnalyticsAgent.Constants;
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
        registry.Register(
            "get_sql_instructions",
            "Один раз перед SQL получи правила SQLite, список таблиц, ID и названия метрик и измерений.",
            semantics.GetSqlInstructions);
        registry.Register(
            "get_table_schema",
            "Получить колонки, типы и ключи одного источника. Нужен для каждой таблицы или представления в SQL.",
            semantics.GetTableSchema);
        registry.Register(
            "get_metric",
            "Формула, фильтры, источники, ID разрезов и правила метрики. Прямые зависимости уже раскрыты.",
            semantics.GetMetric);
        registry.Register(
            "get_dimension",
            "Уточнить смысл разреза или фильтра, синонимы, коды справочника и вычисления по ID измерения.",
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
