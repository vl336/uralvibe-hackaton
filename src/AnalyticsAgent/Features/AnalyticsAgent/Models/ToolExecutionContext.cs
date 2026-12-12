using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class ToolExecutionContext(AnalyticsAccess access)
{
    public AnalyticsAccess Access { get; } = access;
    public HashSet<string> SentRuleIds { get; } = new(StringComparer.Ordinal);
    public List<string> ExecutedSql { get; } = [];
}
