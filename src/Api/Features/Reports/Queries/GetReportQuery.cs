using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Helpers;
using HrAssistant.Features.Reports.Repositories;
using MediatR;

namespace HrAssistant.Features.Reports.Queries;

internal sealed record GetReportQuery(string ReportId) : IRequest<ReportResponse?>;

internal sealed class GetReportHandler(ReportRepository reports) : IRequestHandler<GetReportQuery, ReportResponse?>
{
    public async Task<ReportResponse?> Handle(GetReportQuery request, CancellationToken cancellationToken)
    {
        var report = await reports.FindAsync(request.ReportId, cancellationToken);
        return report is null ? null : new ReportResponse(
            report.Id, report.Title, report.ReportPanels.Select(PanelMapper.ToResponse).ToArray());
    }
}
