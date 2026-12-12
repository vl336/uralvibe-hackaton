namespace HrAssistant.Infrastructure.Llm.Configs;

internal sealed class JudgeConfig
{
    public string? JudgeModel { get; set; }
    public int JudgeTimeoutSeconds { get; set; } = 150;
}
