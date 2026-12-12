using HrAssistant.Data.Contexts;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record RevokeReportAccessCommand(string ReportId, string TargetUserId) : IRequest;

internal sealed class RevokeReportAccessHandler(
    ReportRepository reports,
    HrAssistantDbContext dbContext,
    IReportAccessPolicy accessPolicy)
    : IRequestHandler<RevokeReportAccessCommand>
{
    public async Task Handle(RevokeReportAccessCommand command, CancellationToken cancellationToken)
    {
        var report = await reports.FindForUpdateAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);

        await accessPolicy.EnsureCanManageAccessAsync(report, cancellationToken);

        var existing = report.AccessGrants.FirstOrDefault(g =>
            string.Equals(g.UserId, command.TargetUserId.Trim(), StringComparison.Ordinal));

        if (existing is null)
        {
            return;
        }

        dbContext.ReportAccess.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
