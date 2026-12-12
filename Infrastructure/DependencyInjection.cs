using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Infrastructure.Llm;

namespace HrAssistant.Infrastructure;

internal static class DependencyInjection
{
    private const string AnalyticsAgentSection = "AnalyticsAgent";

    internal static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        services.AddLlmClient(AnalyticsAgentSection);
        return services.AddAnalyticsAgent(AnalyticsAgentSection);
    }
}
