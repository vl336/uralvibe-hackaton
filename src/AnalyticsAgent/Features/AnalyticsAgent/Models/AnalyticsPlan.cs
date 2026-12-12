using System.Text.Json.Serialization;

namespace HrAssistant.Features.AnalyticsAgent.Models;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AnalyticsPlan(
    string Metric,
    string[] GroupBy,
    AnalyticsFilter[] Filters,
    string? StartDate,
    string? EndDate,
    int? Top);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AnalyticsFilter(
    [property: JsonPropertyName("field")] string Field,
    [property: JsonPropertyName("value")] string Value);
