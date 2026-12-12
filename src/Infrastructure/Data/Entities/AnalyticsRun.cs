namespace HrAssistant.Data.Entities;

public sealed class AnalyticsRun
{
    public required string Id { get; set; }
    public required string ConversationId { get; set; }
    public required string UserMessageId { get; set; }
    public string? AssistantMessageId { get; set; }
    public string? ResultId { get; set; }
    public required string Status { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    public Conversation? Conversation { get; set; }
    public ConversationMessage? UserMessage { get; set; }
    public ConversationMessage? AssistantMessage { get; set; }
    public AnalyticsResult? Result { get; set; }
    public Report? Report { get; set; }
}
