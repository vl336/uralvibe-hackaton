using HrAssistant.Features.Reports.Contracts;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;

namespace HrAssistant.Features.Reports;

internal static class DependencyInjection
{
    public static IServiceCollection AddReports(this IServiceCollection services)
    {
        services.AddExceptionHandler<PanelExceptionHandler>();
        services.AddScoped<IReportAccessPolicy, ReportAccessPolicy>();
        services.AddScoped<ReportShareLinkService>();
        services.AddScoped<IReportDraftCreator, ReportDraftService>();
        services.AddScoped<IDashboardReportWriter, DashboardReportWriter>();
        services.AddScoped<ReportCatalogRepository>();
        return services.AddScoped<ReportRepository>();
    }
}
