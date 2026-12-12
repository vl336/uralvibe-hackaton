
namespace HrAssistant.Features.AnalyticsAgent.Configs;

public sealed class AiAgentConfig
{
    public int MaxToolRounds { get; set; } = 16;
    public int MaxToolCalls { get; set; } = 32;
    public int MaxAgentDurationSeconds { get; set; } = 240;
}
