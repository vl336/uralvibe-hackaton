using System.Text.Json;
using System.Text.Json.Serialization;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Reports.Contracts;

namespace HrAssistant.Features.Reports.DTOs.Responses;

/// <summary>Отчёт с панелями и снимком данных.</summary>
public sealed record ReportResponse(
    string Id,
    string Title,
    IReadOnlyList<PanelResponse> Panels,
    string Status = "saved",
    string? SuggestedTitle = null,
    string SourceText = "",
    string DefaultTab = "text",
    string ViewMode = "text",
    ChartSpec? ChartSpec = null,
    ReportViewConfig? ViewConfig = null,
    ReportSnapshotDto? CurrentSnapshot = null,
    string? ExecutedSql = null,
    ReportCapabilitiesDto? Capabilities = null,
    string? ShareUrl = null,
    long Version = 1,
    DateTimeOffset? CreatedAt = null,
    DateTimeOffset? UpdatedAt = null,
    bool IsFavorite = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? ConversationId = null);

/// <summary>Сохранённая конфигурация графика. Позиции начинаются с нуля.</summary>
public sealed record PanelResponse(string Id, int Position, ChartSpec ChartSpec);

/// <summary>Единая модель снимка отчёта для открытия, истории и обновления.</summary>
public sealed record ReportSnapshotDto(
    string Id,
    int SnapshotNo,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Rows,
    bool Truncated,
    string? ExecutedSql,
    DateTimeOffset CreatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ChartResponse>? Charts = null);

public sealed record ReportCapabilitiesDto(
    bool CanEdit,
    bool CanRefresh,
    bool CanShare,
    bool CanViewSql);

public sealed record ReportAccessGrantDto(
    string UserId,
    string Permission,
    string GrantedBy,
    DateTimeOffset GrantedAt);

public sealed record ReportShareLinkDto(
    string Token,
    string ShareUrl,
    DateTimeOffset CreatedAt);
