namespace HrAssistant.Data.Entities;

public sealed class ReportSnapshot
{
    public required string Id { get; set; }
    public required string ReportId { get; set; }
    public int SnapshotNo { get; set; }
    public required string ColumnsJson { get; set; }
    public required string RowsJson { get; set; }
    public string? ChartsJson { get; set; }
    public int RowCount { get; private set; }
    public bool Truncated { get; set; }
    public required string Sql { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Report? Report { get; set; }
}
