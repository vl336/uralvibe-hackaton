using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Streaming;
using StackExchange.Redis;

namespace HrAssistant.Features.AnalyticsAgent;

internal static class DependencyInjection
{
    public static IServiceCollection AddAgentChat(this IServiceCollection services, string? redis)
    {
        services.AddOptions<AnswerCacheConfig>().BindConfiguration("AnalyticsAgent:AnswerCache");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.InstanceName = "metron:answers:";
                options.ConnectionMultiplexerFactory = async () =>
                {
                    var connection = ConfigurationOptions.Parse(redis);
                    connection.AbortOnConnectFail = false;
                    connection.BacklogPolicy = BacklogPolicy.FailFast;
                    connection.ConnectRetry = 1;
                    return await ConnectionMultiplexer.ConnectAsync(connection);
                };
            });
        }

        services.AddScoped<AnswerCacheRepository>();
        services.AddScoped<CachedAgentStream>();
        services.AddScoped<ConversationRepository>();
        services.AddScoped<IReportConversationReader>(provider => provider.GetRequiredService<ConversationRepository>());
        services.AddScoped<IResultChartReader, AnalyticsResultRepository>();
        services.AddScoped<IDashboardSourceReader, DashboardSourceReader>();
        services.AddScoped<AnalyticsResultService>();
        return services.AddScoped<AgentSseStream>();
    }
}
