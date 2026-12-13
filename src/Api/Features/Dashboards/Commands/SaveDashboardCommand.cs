using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Dashboards.DTOs.Requests;
using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Helpers;
using HrAssistant.Features.Dashboards.Models;
using HrAssistant.Features.Dashboards.Repositories;
using HrAssistant.Features.Dashboards.Validation;
using HrAssistant.Features.Reports.Contracts;
using MediatR;

namespace HrAssistant.Features.Dashboards.Commands;

internal sealed record SaveDashboardCommand(string? Id, SaveDashboardRequest Request) : IRequest<DashboardResponse>;

internal sealed class SaveDashboardHandler(
    DashboardRepository repository,
    IDashboardSourceReader reader,
    IDashboardReportWriter reports)
    : IRequestHandler<SaveDashboardCommand, DashboardResponse>
{
    public async Task<DashboardResponse> Handle(SaveDashboardCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var title = request.Title.Trim();
        var entry = command.Id is null
            ? await repository.CreateAsync(request.ConversationId, title, cancellationToken)
            : await GetCurrentAsync(command.Id, request, cancellationToken);
        var board = entry.Board;
        var widgets = request.Widgets.Select(item => item with { Title = item.Title.Trim() }).ToArray();
        var sources = await SelectSourcesAsync(entry, widgets, cancellationToken);

        var report = await reports.PrepareAsync(
            board.ConversationId, sources.Select(source => source.ResultId).Distinct().ToArray(),
            title, request.ReportId, request.ReportVersion, request.ReportViewConfig, cancellationToken);

        board.Title = title;
        board.WidgetsJson = JsonSerializer.Serialize(widgets, JsonSerializerOptions.Web);
        board.SourcesJson = JsonSerializer.Serialize(sources, JsonSerializerOptions.Web);
        await repository.SaveAsync(board, cancellationToken);
        return entry.ToResponse(widgets, sources) with { ReportId = report.Id, ReportVersion = report.Version };
    }

    private async Task<DashboardEntry> GetCurrentAsync(
        string id, SaveDashboardRequest request, CancellationToken cancellationToken)
    {
        var entry = await repository.GetAsync(id, cancellationToken);
        if (request.Version != entry.Board.Version)
        {
            throw new AgentException("Дашборд уже изменён. Откройте актуальную версию.", StatusCodes.Status409Conflict);
        }

        if (request.ConversationId != entry.Board.ConversationId)
        {
            throw new AgentException("Нельзя изменить исходный диалог дашборда.", StatusCodes.Status400BadRequest);
        }

        return entry;
    }

    private async Task<DashboardSource[]> SelectSourcesAsync(
        DashboardEntry entry, IReadOnlyList<DashboardWidget> widgets, CancellationToken cancellationToken)
    {
        // При переносе и растягивании виджета сохраняем последнее обновление его данных.
        var sourceIds = widgets.Select(item => item.SourceId).Distinct(StringComparer.Ordinal).ToArray();
        var selected = entry.Board.ReadSources().ToDictionary(item => item.Id, StringComparer.Ordinal);
        var added = sourceIds.Where(id => !selected.ContainsKey(id)).ToArray();
        if (added.Length > 0)
        {
            var sources = await reader.GetSelectedAsync(entry.Board.ConversationId, added, cancellationToken);
            foreach (var source in sources)
            {
                selected.Add(source.Id, source);
            }
        }

        SaveDashboardCommandValidator.ValidateChartSources(widgets, selected);
        return sourceIds.Select(id => selected[id]).ToArray();
    }
}
