namespace HrAssistant.Data.Entities;

public sealed class ReportPanel
{
    public required string Id { get; set; }

    public required string ReportId { get; set; }

    public int Position { get; set; }

    public required string ChartSpec { get; set; }

    public required string SourceId { get; set; }

    public required string Sql { get; set; }

    public DateTime CreatedAt { get; set; }

    public Report? Report { get; set; }
}
