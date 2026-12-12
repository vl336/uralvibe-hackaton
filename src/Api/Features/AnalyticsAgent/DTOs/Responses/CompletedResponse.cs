using System.Text.Json.Serialization;
using HrAssistant.Api.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.DTOs.Responses;

/// <summary>Финальное событие чата с идентификаторами сохранённых графиков.</summary>
internal sealed record CompletedResponse(
    Guid ConversationId,
    string ResultId,
    string Answer,
    bool NeedsClarification,
    IReadOnlyList<string> ExecutedSql,
    IReadOnlyList<ChartResponse> Charts,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SuggestedReportTitle = null);

internal sealed record ChartResponse(string Id, ChartSpec ChartSpec, ChartData Data);
