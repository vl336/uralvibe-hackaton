namespace HrAssistant.Data.Entities;

public sealed class Report
{
    public required string Id { get; set; }

    public required string OwnerId { get; set; }

    public required string Title { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<ReportPanel> ReportPanels { get; } = [];
}
