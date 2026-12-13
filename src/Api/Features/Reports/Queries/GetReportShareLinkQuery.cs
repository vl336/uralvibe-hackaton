using HrAssistant.Data.Contexts;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Queries;

internal sealed record GetReportShareLinkQuery(string ReportId) : IRequest<ReportShareLinkDto?>;

internal sealed class GetReportShareLinkHandler(
    ReportRepository reports,
    HrAssistantDbContext db,
    IReportAccessPolicy accessPolicy)
    : IRequestHandler<GetReportShareLinkQuery, ReportShareLinkDto?>
{
    public async Task<ReportShareLinkDto?> Handle(
        GetReportShareLinkQuery request,
        CancellationToken cancellationToken)
    {
        var report = await reports.FindAsync(request.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(request.ReportId);

        await accessPolicy.EnsureCanManageAccessAsync(report, cancellationToken);

        var link = await db.ReportShareLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.ReportId == report.Id && item.RevokedAt == null,
                cancellationToken);

        return link is null ? null : ReportShareLinkService.ToDto(link);
    }
}
