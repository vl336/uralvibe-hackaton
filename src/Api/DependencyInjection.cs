using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.Conversations;
using HrAssistant.Features.Reports;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Api;

internal static class DependencyInjection
{
    internal static IServiceCollection AddApiFeatures(
        this IServiceCollection services, string? applicationDb)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICurrentUserContext, ClaimsCurrentUserContext>();

        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddDbContext<HrAssistantDbContext>(options =>
            options.UseNpgsql(applicationDb).UseSnakeCaseNamingConvention());
        services.AddScoped<LocalWorkspace>();
        services.AddAgentChat();
        services.AddConversations();
        services.AddReports();
        return services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse");
    }
}
