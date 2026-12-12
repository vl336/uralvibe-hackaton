using HrAssistant.Data.Configs;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Infrastructure.Llm;

namespace HrAssistant.Infrastructure;

internal static class DependencyInjection
{
    private const string AnalyticsAgentSection = "AnalyticsAgent";

    internal static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddLlmClient(AnalyticsAgentSection);
        services.AddOptions<DatabaseConfig>().BindConfiguration(AnalyticsAgentSection);
        return services.AddAnalyticsAgent(AnalyticsAgentSection);
    }
}
