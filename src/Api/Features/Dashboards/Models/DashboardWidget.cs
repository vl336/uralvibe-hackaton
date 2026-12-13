namespace HrAssistant.Features.Dashboards.Models;

public sealed record DashboardWidget(Guid Id, string SourceId, string Title, int X, int Y, int W, int H);
