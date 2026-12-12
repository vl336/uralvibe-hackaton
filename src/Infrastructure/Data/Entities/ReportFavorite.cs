namespace HrAssistant.Data.Entities;

public sealed class ReportFavorite
{
    public Guid UserId { get; set; }
    public required string ReportId { get; set; }
}
