using System.Text.Json.Serialization;
using HrAssistant.Api.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.DTOs.Responses;

/// <summary>Финальное событие чата с идентификаторами сохранённых графиков и отчёта.</summary>
internal sealed record CompletedResponse(
    string ResultId,
    string Answer,
    bool NeedsClarification,
    IReadOnlyList<string> ExecutedSql,
    IReadOnlyList<ChartResponse> Charts,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SuggestedReportTitle = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ConversationId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RunId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReportId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PrimaryDataSetId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ChartSpec? ChartSpec = null);

internal sealed record ChartResponse(string Id, ChartSpec ChartSpec, ChartData Data);
