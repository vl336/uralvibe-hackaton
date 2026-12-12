using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;

namespace HrAssistant.Features.Reports;

internal static class DependencyInjection
{
    public static IServiceCollection AddReports(this IServiceCollection services)
    {
        services.AddExceptionHandler<PanelExceptionHandler>();
        return services.AddScoped<ReportRepository>();
    }
}
