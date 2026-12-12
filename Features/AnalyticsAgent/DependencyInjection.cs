using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;
using HrAssistant.Features.AnalyticsAgent.Streaming;
using HrAssistant.Features.AnalyticsAgent.Tools;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent;

internal static class DependencyInjection
{
    internal static IServiceCollection AddAnalyticsAgent(
        this IServiceCollection services,
        string sectionName)
    {
        services.AddOptions<AiAgentConfig>().BindConfiguration(sectionName);

        services.AddSingleton<ConnectionFactory>();
        services.AddSingleton<DbSchemaReader>();
        services.AddSingleton<SqlQueryResultReader>();
        services.AddSingleton<SqlQueryExecutor>();
        services.AddSingleton<GetSchemaTool>();
        services.AddSingleton<QueryAnalyticsTool>();
        services.AddSingleton<ToolRegistry>(ToolConfigurator.CreateRegistry);
        services.AddSingleton<ToolRunner>();
        services.AddSingleton<AgentSseStream>();
        return services.AddSingleton<IAiAgent, AgentCore>();
    }
}
