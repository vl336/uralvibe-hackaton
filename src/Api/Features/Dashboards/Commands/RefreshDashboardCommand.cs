using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Helpers;
using HrAssistant.Features.Dashboards.Repositories;
using MediatR;

namespace HrAssistant.Features.Dashboards.Commands;

internal sealed record RefreshDashboardCommand(string Id) : IRequest<DashboardResponse>;

internal sealed class RefreshDashboardHandler(DashboardRepository repository, IDashboardSourceReader reader)
    : IRequestHandler<RefreshDashboardCommand, DashboardResponse>
{
    public async Task<DashboardResponse> Handle(RefreshDashboardCommand command, CancellationToken cancellationToken)
    {
        var entry = await repository.GetAsync(command.Id, cancellationToken);
        var board = entry.Board;
        var widgets = board.ReadWidgets();
        var sourceIds = widgets.Select(item => item.SourceId).Distinct(StringComparer.Ordinal).ToArray();
        var sources = await reader.RefreshAsync(board.ConversationId, sourceIds, cancellationToken);
        board.SourcesJson = JsonSerializer.Serialize(sources, JsonSerializerOptions.Web);
        await repository.SaveAsync(board, cancellationToken);
        return entry.ToResponse(widgets, sources);
    }
}
