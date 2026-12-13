using HrAssistant.Features.Dashboards.Repositories;

namespace HrAssistant.Features.Dashboards;

internal static class DependencyInjection
{
    internal static IServiceCollection AddDashboards(this IServiceCollection services) =>
        services.AddScoped<DashboardRepository>();
}
