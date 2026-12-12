using HrAssistant.Features.Usage.Configs;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.Usage.Services;

internal sealed class AnswerQualityWorker(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IOptions<UsageJudgeConfig> options,
    ILogger<AnswerQualityWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = options.Value;
        if (!config.Enabled || config.MaxCallsPerDay <= 0
            || string.IsNullOrWhiteSpace(configuration.GetConnectionString("Application"))
            || string.IsNullOrWhiteSpace(configuration["AnalyticsAgent:OpenAIApiKey"]))
        {
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Clamp(config.PollSeconds, 1, 300));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<AnswerQualityService>();
                if (await service.EvaluateNextAsync(stoppingToken))
                {
                    continue;
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Не удалось обработать очередь оценки. Тип ошибки {ErrorType}.", exception.GetType().Name);
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}
