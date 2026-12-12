using HrAssistant.Api.Features.Common.Contracts;

namespace HrAssistant.Features.Reports.DTOs.Responses;

/// <summary>Новый снимок данных для замены всех строк панели.</summary>
public sealed record RefreshPanelResponse(string PanelId, DateTimeOffset RefreshedAt, ChartData Data);
