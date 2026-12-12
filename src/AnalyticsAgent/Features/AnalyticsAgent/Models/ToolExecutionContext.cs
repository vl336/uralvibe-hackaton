using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class ToolExecutionContext(AnalyticsAccess access, bool allowMetricQueries = true)
{
    public AnalyticsAccess Access { get; } = access;
    public bool AllowMetricQueries { get; } = allowMetricQueries;
    public HashSet<string> SentRuleIds { get; } = new(StringComparer.Ordinal);
    public List<string> ExecutedSql { get; } = [];
}
