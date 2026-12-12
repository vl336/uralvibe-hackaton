namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class ToolExecutionContext
{
    public QuerySchema Schema { get; } = new();
    public List<string> ExecutedSql { get; } = [];
}
