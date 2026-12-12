using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Streaming;

namespace HrAssistant.Features.AnalyticsAgent;

internal static class DependencyInjection
{
    public static IServiceCollection AddAgentChat(this IServiceCollection services)
    {
        services.AddScoped<AnalyticsResultRepository>();
        services.AddScoped<IResultChartReader>(sp => sp.GetRequiredService<AnalyticsResultRepository>());
        services.AddScoped<AnalyticsResultService>();
        return services.AddScoped<AgentSseStream>();
    }
}
