using HrAssistant.Data.Contexts;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record RevokeReportShareLinkCommand(string ReportId) : IRequest;

internal sealed class RevokeReportShareLinkHandler(
    ReportRepository reports,
    HrAssistantDbContext db,
    IReportAccessPolicy accessPolicy,
    TimeProvider timeProvider)
    : IRequestHandler<RevokeReportShareLinkCommand>
{
    public async Task Handle(RevokeReportShareLinkCommand command, CancellationToken cancellationToken)
    {
        var report = await reports.FindForUpdateAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);

        await accessPolicy.EnsureCanManageAccessAsync(report, cancellationToken);

        var activeLinks = await db.ReportShareLinks
            .Where(item => item.ReportId == report.Id && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        if (activeLinks.Count == 0)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var linkIds = activeLinks.Select(item => item.Id).ToArray();
        foreach (var link in activeLinks)
        {
            link.RevokedAt = now;
        }

        var grantedViaLink = await db.ReportAccess
            .Where(grant => grant.ReportId == report.Id && grant.ShareLinkId != null && linkIds.Contains(grant.ShareLinkId))
            .ToListAsync(cancellationToken);

        if (grantedViaLink.Count > 0)
        {
            db.ReportAccess.RemoveRange(grantedViaLink);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
