using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Helpers;
using HrAssistant.Features.Reports.Repositories;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record AddPanelCommand(string ReportId, string ResultId, string ChartId) : IRequest<PanelResponse?>;

internal sealed class AddPanelHandler(IResultChartReader charts, ReportRepository reports)
    : IRequestHandler<AddPanelCommand, PanelResponse?>
{
    public async Task<PanelResponse?> Handle(AddPanelCommand request, CancellationToken cancellationToken)
    {
        var chart = await charts.FindAsync(request.ResultId, request.ChartId, cancellationToken);
        if (chart is null)
        {
            return null;
        }

        var panel = await reports.AppendAsync(request.ReportId, chart, cancellationToken);
        return panel is null ? null : PanelMapper.ToResponse(panel);
    }
}
