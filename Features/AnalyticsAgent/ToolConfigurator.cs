using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace HrAssistant.Features.AnalyticsAgent;

internal static class ToolConfigurator
{
    public static ToolRegistry CreateRegistry(IServiceProvider services)
    {
        var registry = new ToolRegistry();
        registry.Register(
            "get_schema",
            "Получить разрешённые таблицы и столбцы аналитической БД перед составлением SQL.",
            services.GetRequiredService<GetSchemaTool>().ExecuteAsync);
        registry.Register(
            "query_analytics",
            "Выполнить один SELECT по схеме из get_schema и вернуть набор данных. " +
            "Предпочитай агрегаты и исключай прямые идентификаторы.",
            services.GetRequiredService<QueryAnalyticsTool>().ExecuteAsync,
            requiresSchema: true);
        registry.Register(
            "request_clarification",
            "Задать один уточняющий вопрос, если неясны показатель, период, группа сотрудников и так далее",
            RequestClarificationTool.Execute);
        return registry;
    }
}
