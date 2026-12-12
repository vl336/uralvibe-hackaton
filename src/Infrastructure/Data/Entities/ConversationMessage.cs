namespace HrAssistant.Data.Entities;

public sealed class ConversationMessage
{
    public required string Id { get; set; }
    public required string ConversationId { get; set; }
    public long SequenceNo { get; set; }
    public required string Role { get; set; }
    public required string Content { get; set; }
    public bool NeedsClarification { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Conversation? Conversation { get; set; }
}
