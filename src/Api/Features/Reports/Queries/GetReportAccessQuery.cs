using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Queries;

internal sealed record GetReportAccessQuery(string ReportId) : IRequest<IReadOnlyList<ReportAccessGrantDto>>;

internal sealed class GetReportAccessHandler(
    ReportRepository reports,
    IReportAccessPolicy accessPolicy)
    : IRequestHandler<GetReportAccessQuery, IReadOnlyList<ReportAccessGrantDto>>
{
    public async Task<IReadOnlyList<ReportAccessGrantDto>> Handle(
        GetReportAccessQuery request,
        CancellationToken cancellationToken)
    {
        var report = await reports.FindAsync(request.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(request.ReportId);

        await accessPolicy.EnsureCanManageAccessAsync(report, cancellationToken);

        return report.AccessGrants
            .OrderBy(g => g.GrantedAt)
            .Select(g => new ReportAccessGrantDto(g.UserId, g.Permission, g.GrantedBy, g.GrantedAt))
            .ToArray();
    }
}
