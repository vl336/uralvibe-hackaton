namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed class ToolExecutionContext
{
    public DbSchemaSnapshot? Schema { get; set; }
    public List<string> ExecutedSql { get; } = [];
}
