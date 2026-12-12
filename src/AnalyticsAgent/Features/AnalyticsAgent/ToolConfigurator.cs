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
            "Получить правила написания SQL, разрешённые схемы, названия таблиц и ID метрик. Начни с этого инструмента.",
            semantics.GetSqlInstructions);
        registry.Register(
            "get_database_schema",
            "Получить обзор бизнес-понятий, синонимов, связей, измерений, метрик и правил без списков колонок.",
            semantics.GetDatabaseSchema);
        registry.Register(
            "get_table_schema",
            "Получить колонки, ключи, связи, измерения и правила одной таблицы или представления по имени.",
            semantics.GetTableSchema);
        registry.Register(
            "get_metric",
            "Получить формулу, фильтры, допустимые измерения, зависимости и правила одной метрики по ID.",
            semantics.GetMetric);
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
