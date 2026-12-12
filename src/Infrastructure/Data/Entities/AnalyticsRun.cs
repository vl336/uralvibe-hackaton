namespace HrAssistant.Data.Entities;

public sealed class AnalyticsRun
{
    public required string Id { get; set; }
    public Guid ConversationId { get; set; }
    public required string Status { get; set; }
    public string? ResultId { get; set; }
    public AnalyticsResult? Result { get; set; }
    public string? ErrorMessage { get; set; }
    public bool CacheHit { get; set; }
    public string? CachedFromRunId { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public int? LlmCalls { get; set; }
    public int? InputTokens { get; set; }
    public int? OutputTokens { get; set; }
    public decimal? Cost { get; set; }
    public string? CostUnit { get; set; }
    public decimal? CostLimit { get; set; }
    public long? DurationMs { get; set; }
    public string? TypicalQuestionId { get; set; }
    public string? Topic { get; set; }
    public int JudgeCalls { get; set; }
    public DateTimeOffset? JudgeStartedAt { get; set; }
    public DateTimeOffset? JudgeFinishedAt { get; set; }
    public bool? IsCorrect { get; set; }
}
