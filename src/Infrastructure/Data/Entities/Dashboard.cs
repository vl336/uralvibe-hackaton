namespace HrAssistant.Data.Entities;

public sealed class Dashboard
{
    public required string Id { get; set; }
    public Guid OwnerId { get; set; }
    public Guid ConversationId { get; set; }
    public required string AccessScope { get; set; }
    public required string Title { get; set; }
    public string WidgetsJson { get; set; } = "[]";
    public int WidgetCount { get; private set; }
    public string SourcesJson { get; set; } = "[]";
    public long Version { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? ShareToken { get; set; }
}
