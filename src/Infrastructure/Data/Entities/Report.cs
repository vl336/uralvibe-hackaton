namespace HrAssistant.Data.Entities;

public sealed class Report
{
    public required string Id { get; set; }

    public required string OwnerId { get; set; }

    public string? AccessScope { get; set; }

    public required string Title { get; set; }

    public string Status { get; set; } = "saved";

    public Guid? ConversationId { get; set; }

    public string? SourceRunId { get; set; }

    public string? ResultId { get; set; }

    public string? SuggestedTitle { get; set; }

    public string SourceText { get; set; } = string.Empty;

    public string ViewMode { get; set; } = "text";

    public string? ChartSpec { get; set; }

    public string ViewConfig { get; set; } = "{}";

    public string? DataScope { get; set; }

    public long Version { get; set; } = 1;

    public DateTime CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<ReportPanel> ReportPanels { get; } = [];

    public ReportTemplate? Template { get; set; }

    public ICollection<ReportSnapshot> Snapshots { get; } = [];

    public ICollection<ReportAccess> AccessGrants { get; } = [];

    public ICollection<ReportShareLink> ShareLinks { get; } = [];

    public ICollection<ReportFavorite> Favorites { get; } = [];
}
