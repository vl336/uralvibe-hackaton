using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record GrantReportAccessCommand(
    string ReportId,
    string TargetUserId,
    string Permission) : IRequest<ReportAccessGrantDto>;

internal sealed class GrantReportAccessHandler(
    ReportRepository reports,
    HrAssistantDbContext dbContext,
    IReportAccessPolicy accessPolicy,
    ICurrentUserContext currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<GrantReportAccessCommand, ReportAccessGrantDto>
{
    public async Task<ReportAccessGrantDto> Handle(
        GrantReportAccessCommand command,
        CancellationToken cancellationToken)
    {
        var report = await reports.FindForUpdateAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);

        await accessPolicy.EnsureCanManageAccessAsync(report, cancellationToken);

        var targetUserId = command.TargetUserId.Trim();
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            throw new ArgumentException("Укажите идентификатор пользователя.", nameof(command));
        }

        if (!string.Equals(command.Permission, "viewer", StringComparison.Ordinal))
        {
            throw new ArgumentException("Поддерживается только право 'viewer'.", nameof(command));
        }

        var existing = report.AccessGrants.FirstOrDefault(g =>
            string.Equals(g.UserId, targetUserId, StringComparison.Ordinal));

        if (existing is not null)
        {
            return new ReportAccessGrantDto(existing.UserId, existing.Permission, existing.GrantedBy, existing.GrantedAt);
        }

        var grant = new ReportAccess
        {
            ReportId = report.Id,
            UserId = targetUserId,
            Permission = "viewer",
            GrantedBy = currentUser.UserId,
            GrantedAt = timeProvider.GetUtcNow()
        };

        dbContext.ReportAccess.Add(grant);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ReportAccessGrantDto(grant.UserId, grant.Permission, grant.GrantedBy, grant.GrantedAt);
    }
}
