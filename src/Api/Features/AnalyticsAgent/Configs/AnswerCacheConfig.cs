namespace HrAssistant.Features.AnalyticsAgent.Configs;

internal sealed class AnswerCacheConfig
{
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromHours(1);
}
