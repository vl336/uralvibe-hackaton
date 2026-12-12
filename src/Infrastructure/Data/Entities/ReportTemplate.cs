namespace HrAssistant.Data.Entities;

public sealed class ReportTemplate
{
    public required string Id { get; set; }
    public required string ReportId { get; set; }
    public required string DataSetId { get; set; }
    public required string SourceId { get; set; }
    public required string Sql { get; set; }
    public string? ChartSpec { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Report? Report { get; set; }
}
