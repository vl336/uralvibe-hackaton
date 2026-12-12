
namespace HrAssistant.Features.AnalyticsAgent.Configs;

public sealed class AiAgentConfig
{
    public int MaxToolRounds { get; set; } = 10;
    public int MaxToolCalls { get; set; } = 16;
    public int MaxAgentDurationSeconds { get; set; } = 120;
}
