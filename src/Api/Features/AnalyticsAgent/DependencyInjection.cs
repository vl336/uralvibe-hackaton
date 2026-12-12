using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.AnalyticsAgent.Streaming;

namespace HrAssistant.Api;

internal static class DependencyInjection
{
    internal static IServiceCollection AddApiFeatures(
        this IServiceCollection services)
    {
        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddSingleton<AgentSseStream>();
        return services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse");
    }
}
