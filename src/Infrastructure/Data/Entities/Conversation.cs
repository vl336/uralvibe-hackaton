namespace HrAssistant.Data.Entities;

public sealed class Conversation
{
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }

    public string? AccessScope { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<ConversationEntry> Entries { get; } = [];
}
