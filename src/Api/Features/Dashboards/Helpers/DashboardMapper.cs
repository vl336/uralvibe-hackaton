using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Models;

namespace HrAssistant.Features.Dashboards.Helpers;

internal static class DashboardMapper
{
    public static DashboardWidget[] ReadWidgets(this Dashboard board) =>
        JsonSerializer.Deserialize<DashboardWidget[]>(board.WidgetsJson, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("Не удалось прочитать расположение виджетов.");

    public static DashboardSource[] ReadSources(this Dashboard board) =>
        JsonSerializer.Deserialize<DashboardSource[]>(board.SourcesJson, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("Не удалось прочитать данные дашборда.");

    public static DashboardResponse ToResponse(
        this DashboardEntry entry,
        IReadOnlyList<DashboardWidget>? widgets = null,
        IReadOnlyList<DashboardSource>? sources = null)
    {
        var board = entry.Board;
        sources ??= board.ReadSources();
        if (!entry.CanEdit)
        {
            sources = sources.Select(source => source with { Question = string.Empty }).ToArray();
        }

        return new DashboardResponse(
            board.Id, board.ConversationId, board.Title, board.UpdatedAt, board.Version,
            widgets ?? board.ReadWidgets(), sources, entry.CanEdit, entry.CanShare,
            entry.CanShare ? board.ShareToken : null);
    }
}
