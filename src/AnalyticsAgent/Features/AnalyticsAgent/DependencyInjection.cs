using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;
using HrAssistant.Features.AnalyticsAgent.Tools;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Infrastructure.Langfuse;
using HrAssistant.Infrastructure.Langfuse.Configs;
using HrAssistant.Infrastructure.Llm;

namespace HrAssistant.Features.AnalyticsAgent;

public static class DependencyInjection
{
    public static IServiceCollection AddAnalyticsAgent(
        this IServiceCollection services,
        string sectionName,
        string tracingSectionName)
    {
        services.AddOptions<AiAgentConfig>().BindConfiguration(sectionName);
        services.AddOptions<DatabaseConfig>().BindConfiguration(sectionName);
        services.AddLlmClient(sectionName);
        services.AddOptions<LangfuseConfig>().BindConfiguration(tracingSectionName);
        services.AddHostedService<LangfuseTracing>();

        services.AddSingleton<ConnectionFactory>();
        services.AddSingleton<SemanticCatalog>();
        services.AddSingleton<SqlQueryResultReader>();
        services.AddSingleton<SqlQueryExecutor>();
        services.AddSingleton<IAnalyticsQueryRunner, AnalyticsQueryRunner>();
        services.AddSingleton<SemanticTools>();
        services.AddSingleton<QueryAnalyticsTool>();
        services.AddSingleton<ToolRegistry>(ToolConfigurator.CreateRegistry);
        services.AddSingleton<ToolRunner>();
        return services.AddSingleton<IAiAgent, AgentCore>();
    }
}
