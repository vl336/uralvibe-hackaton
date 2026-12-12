namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record MetricSource(
    string Table,
    string Value,
    string Population,
    string Date,
    string Condition,
    string Organization = "f.ou_id");
