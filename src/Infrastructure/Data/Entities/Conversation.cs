namespace HrAssistant.Data.Entities;

public sealed class Conversation
{
    public required string Id { get; set; }
    public required string OwnerId { get; set; }
    public required string Title { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<ConversationMessage> Messages { get; } = [];
    public ICollection<AnalyticsRun> Runs { get; } = [];
}
