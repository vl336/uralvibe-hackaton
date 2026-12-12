namespace HrAssistant.Features.Usage.Configs;

internal sealed class UsageJudgeConfig
{
    public bool Enabled { get; set; } = true;
    public int MaxCallsPerDay { get; set; } = 200;
    public int TimeoutSeconds { get; set; } = 30;
    public int PollSeconds { get; set; } = 5;
}
