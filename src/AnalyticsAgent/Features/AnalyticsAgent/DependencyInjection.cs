using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;
using HrAssistant.Features.AnalyticsAgent.Tools;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Telemetry;
using HrAssistant.Infrastructure.Langfuse;
using HrAssistant.Infrastructure.Langfuse.Configs;
using HrAssistant.Infrastructure.Llm;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.AnalyticsAgent;

public static class DependencyInjection
{
    public static IServiceCollection AddAnalyticsAgent(
        this IServiceCollection services,
        string sectionName,
        string tracingSectionName)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<AiAgentConfig>().BindConfiguration(sectionName);
        services.AddOptions<DatabaseConfig>().BindConfiguration(sectionName);
        services.AddLlmClient(sectionName);
        services.AddOptions<LangfuseConfig>().BindConfiguration(tracingSectionName);
        services.AddHostedService<LangfuseTracing>();

        services.AddSingleton<ConnectionFactory>();
        services.AddSingleton<IOrganizationDirectory, OrganizationDirectory>();
        services.AddSingleton<IAnalyticsDataVersion>(provider => provider.GetRequiredService<ConnectionFactory>());
        services.AddSingleton<SemanticCatalog>();
        services.AddSingleton<SqlQueryResultReader>();
        services.AddSingleton<SqlQueryExecutor>();
        services.AddScoped<IAnalyticsQueryRunner, AnalyticsQueryRunner>();
        services.AddScoped<IHeadcountDashboard, HeadcountDashboardReader>();
        services.AddSingleton<SemanticTools>();
        services.AddSingleton<QueryAnalyticsTool>();
        services.AddSingleton<TypicalAnalyticsTools>();
        services.AddSingleton<ToolRegistry>(ToolConfigurator.CreateRegistry);
        services.AddSingleton(provider =>
        {
            var tracing = provider.GetRequiredService<IOptions<LangfuseConfig>>().Value;
            var captureTools = tracing.CaptureToolPayloads
                && Uri.TryCreate(tracing.BaseUrl, UriKind.Absolute, out var endpoint)
                && endpoint.Scheme is "http" or "https"
                && endpoint.IsLoopback;
            // История модели содержит аргументы и результаты инструментов.
            return new AgentTraceFactory(captureTools, captureTools && tracing.CaptureModelPayloads);
        });
        services.AddSingleton<ToolRunner>();
        return services.AddScoped<IAiAgent, AgentCore>();
    }
}
