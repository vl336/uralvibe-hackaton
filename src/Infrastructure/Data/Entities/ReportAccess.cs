namespace HrAssistant.Data.Entities;

public sealed class ReportAccess
{
    public required string ReportId { get; set; }
    public required string UserId { get; set; }
    public string Permission { get; set; } = "viewer";
    public required string GrantedBy { get; set; }
    public DateTimeOffset GrantedAt { get; set; }
    public string? ShareLinkId { get; set; }

    public Report? Report { get; set; }
}
