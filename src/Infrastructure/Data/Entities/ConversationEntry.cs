namespace HrAssistant.Data.Entities;

public sealed class ConversationEntry
{
    public Guid ConversationId { get; set; }

    public int Position { get; set; }

    public required string ResultId { get; set; }

    public required string Question { get; set; }

    public required string Answer { get; set; }

    public bool NeedsClarification { get; set; }

    public string[] ClarificationOptions { get; set; } = [];

    public required string[] ExecutedSql { get; set; }

    public required AnalyticsResult Result { get; set; }
}
