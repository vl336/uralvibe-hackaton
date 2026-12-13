using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Queries;

internal sealed record GetReportSnapshotsQuery(string ReportId) : IRequest<IReadOnlyList<ReportSnapshotDto>>;

internal sealed class GetReportSnapshotsHandler(
    ReportRepository reports,
    IReportAccessPolicy accessPolicy)
    : IRequestHandler<GetReportSnapshotsQuery, IReadOnlyList<ReportSnapshotDto>>
{
    public async Task<IReadOnlyList<ReportSnapshotDto>> Handle(
        GetReportSnapshotsQuery request,
        CancellationToken cancellationToken)
    {
        var report = await reports.FindWithHistoryAsync(request.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(request.ReportId);

        var evaluation = await accessPolicy.EnsureCanReadAsync(report, cancellationToken);

        return report.Snapshots
            .OrderByDescending(s => s.SnapshotNo)
            .Select(s => ReportSnapshotMapper.ToDto(s, evaluation.Capabilities.CanViewSql))
            .ToArray();
    }
}
