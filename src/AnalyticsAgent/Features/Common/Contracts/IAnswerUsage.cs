namespace HrAssistant.Features.Common.Contracts;

public interface IAnswerUsage
{
    void Reset();
    ModelUsage Snapshot();
}

public sealed record ModelUsage(
    int LlmCalls,
    int? InputTokens,
    int? OutputTokens,
    decimal? Cost,
    string? CostUnit,
    decimal? CostLimit)
{
    public bool? WithinBudget => CostLimit.HasValue && Cost.HasValue ? Cost <= CostLimit : null;
}
