namespace HrAssistant.Features.Usage.DTOs.Responses;

public sealed record UsageDashboardResponse(
    int Days,
    DateTimeOffset From,
    DateTimeOffset To,
    int Questions,
    int Completed,
    int Clarifications,
    int Failed,
    int Cancelled,
    int Running,
    int CacheHits,
    long LlmCalls,
    long JudgeCalls,
    long InputTokens,
    long OutputTokens,
    decimal? Cost,
    string? CostUnit,
    int PricedQuestions,
    UsageLatency Latency,
    UsageQuality Quality,
    IReadOnlyList<UsageTopic> Topics);

public sealed record UsageTopic(string Topic, int Questions);

public sealed record UsageLatency(UsagePercentiles All, UsagePercentiles Typical);

public sealed record UsagePercentiles(int Count, double? P50Ms, double? P95Ms);

public sealed record UsageQuality(
    int Eligible,
    int Evaluated,
    int Correct,
    int Incorrect,
    int Pending,
    int Failed,
    double? Accuracy,
    double? Coverage);
