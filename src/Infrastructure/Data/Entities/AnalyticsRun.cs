namespace HrAssistant.Data.Entities;

public sealed class AnalyticsRun
{
    public required string Id { get; set; }
    public Guid ConversationId { get; set; }
    public required string Status { get; set; }
    public string? ResultId { get; set; }
    public AnalyticsResult? Result { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
}
