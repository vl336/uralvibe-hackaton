namespace HrAssistant.Data.Entities;

public sealed class ReportShareLink
{
    public required string Id { get; set; }
    public required string ReportId { get; set; }
    public required string Token { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    public Report? Report { get; set; }
}
