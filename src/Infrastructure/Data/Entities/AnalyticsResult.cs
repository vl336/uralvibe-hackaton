namespace HrAssistant.Data.Entities;

public sealed class AnalyticsResult
{
    public required string Id { get; set; }

    public required string OwnerId { get; set; }

    public string? AccessScope { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? SuggestedReportTitle { get; set; }

    public string? DashboardDataJson { get; set; }

    public ICollection<ResultChart> ResultCharts { get; } = [];
}
