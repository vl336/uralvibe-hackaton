using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Validation;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Repositories;
using MediatR;

namespace HrAssistant.Features.Reports.Queries;

internal sealed record RefreshPanelQuery(string ReportId, string PanelId) : IRequest<RefreshPanelResponse?>;

internal sealed class RefreshPanelHandler(ReportRepository reports, IAnalyticsQueryRunner runner)
    : IRequestHandler<RefreshPanelQuery, RefreshPanelResponse?>
{
    public async Task<RefreshPanelResponse?> Handle(RefreshPanelQuery request, CancellationToken cancellationToken)
    {
        var panel = await reports.FindPanelAsync(request.ReportId, request.PanelId, cancellationToken);
        if (panel is null)
        {
            return null;
        }

        var spec = ChartSpecReader.Read(panel.ChartSpec);
        var data = await runner.ExecuteAsync(panel.SourceId, panel.Sql, cancellationToken);
        if (!ChartValidator.IsValid(spec, data, allowEmpty: true))
        {
            throw new AgentException("Обновлённые данные не соответствуют полям или типу сохранённого графика.", 409);
        }

        return new RefreshPanelResponse(panel.Id, DateTimeOffset.UtcNow, ChartData.From(data));
    }
}
