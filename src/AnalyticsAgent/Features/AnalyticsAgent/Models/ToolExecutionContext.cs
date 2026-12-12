namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class ToolExecutionContext
{
    public QuerySchema Schema { get; } = new();
    public HashSet<string> SentRuleIds { get; } = new(StringComparer.Ordinal);
    public List<string> ExecutedSql { get; } = [];
}
