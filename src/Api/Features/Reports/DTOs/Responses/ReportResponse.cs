using HrAssistant.Api.Features.Common.Contracts;

namespace HrAssistant.Features.Reports.DTOs.Responses;

/// <summary>Отчёт с панелями в порядке отображения.</summary>
public sealed record ReportResponse(string Id, string Title, IReadOnlyList<PanelResponse> Panels);

/// <summary>Сохранённая конфигурация графика. Позиции начинаются с нуля.</summary>
public sealed record PanelResponse(string Id, int Position, ChartSpec ChartSpec);
