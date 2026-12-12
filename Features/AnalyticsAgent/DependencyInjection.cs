using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent;

internal static class DependencyInjection
{
    internal static IServiceCollection AddAnalyticsAgent(
        this IServiceCollection services,
        string sectionName)
    {
        services.AddOptions<AiAgentConfig>().BindConfiguration(sectionName);

        services.AddSingleton<ToolRegistry>(ToolConfigurator.CreateRegistry);
        services.AddSingleton<ToolRunner>();
        return services.AddSingleton<IAiAgent, AgentCore>();
    }
}
