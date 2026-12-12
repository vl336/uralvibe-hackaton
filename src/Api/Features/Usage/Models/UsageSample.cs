namespace HrAssistant.Features.Usage.Models;

internal sealed record UsageSample(
    string Status,
    string? Topic,
    bool CacheHit,
    bool Typical,
    long? DurationMs,
    int? LlmCalls,
    int JudgeCalls,
    int? InputTokens,
    int? OutputTokens,
    decimal? Cost,
    string? CostUnit,
    bool? IsCorrect,
    bool JudgmentFailed);
