using System.Text.Json.Serialization;
using HrAssistant.Api.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.DTOs.Responses;

/// <summary>Диалог в списке пользователя, начиная с недавно обновлённых.</summary>
public sealed record ConversationSummaryResponse(
    Guid ConversationId, string FirstQuestion, DateTimeOffset UpdatedAt, string? Title);

/// <summary>Страница завершённых реплик в порядке диалога.</summary>
public sealed record ConversationResponse(
    Guid ConversationId, IReadOnlyList<ConversationEntryResponse> Items, string? Title);

/// <summary>Сохранённая пара вопроса и ответа, включая уточнения агента.</summary>
public sealed record ConversationEntryResponse(
    int Position,
    string Question,
    string Answer,
    bool NeedsClarification,
    DateTimeOffset CreatedAt,
    string ResultId,
    IReadOnlyList<string> ExecutedSql,
    IReadOnlyList<ConversationChartResponse> Charts,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SuggestedReportTitle,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReportId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? ClarificationOptions = null);

/// <summary>Сохранённая привязка графика без повторного выполнения аналитического запроса.</summary>
public sealed record ConversationChartResponse(string Id, ChartSpec ChartSpec);
