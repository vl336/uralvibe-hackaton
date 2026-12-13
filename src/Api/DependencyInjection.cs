using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.Dashboards;
using HrAssistant.Features.Evaluations;
using HrAssistant.Features.Reports;
using HrAssistant.Features.Speech;
using HrAssistant.Features.Usage;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Api;

internal static class DependencyInjection
{
    internal static IServiceCollection AddApiFeatures(
        this IServiceCollection services, string? applicationDb, string? redis)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICurrentUserContext, ClaimsCurrentUserContext>();

        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddDbContext<HrAssistantDbContext>(options =>
            options.UseNpgsql(applicationDb).UseSnakeCaseNamingConvention());
        services.AddAgentChat(redis);
        services.AddTypicalQuestions();
        services.AddReports();
        services.AddDashboards();
        services.AddSpeech();
        services.AddUsage();
        return services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse");
    }
}
