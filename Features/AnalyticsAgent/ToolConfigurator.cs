using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Tools;

namespace HrAssistant.Features.AnalyticsAgent;

internal static class ToolConfigurator
{
    public static ToolRegistry CreateRegistry(IServiceProvider _)
    {
        var registry = new ToolRegistry();
        registry.Register(
            "request_clarification",
            "Задать один уточняющий вопрос, если неясны показатель, период, группа сотрудников и так далее",
            RequestClarificationTool.Execute);
        return registry;
    }
}
