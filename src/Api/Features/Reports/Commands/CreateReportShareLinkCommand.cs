using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record CreateReportShareLinkCommand(string ReportId) : IRequest<ReportShareLinkDto>;

internal sealed class CreateReportShareLinkHandler(
    ReportRepository reports,
    HrAssistantDbContext db,
    IReportAccessPolicy accessPolicy,
    ICurrentUserContext currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<CreateReportShareLinkCommand, ReportShareLinkDto>
{
    public async Task<ReportShareLinkDto> Handle(
        CreateReportShareLinkCommand command,
        CancellationToken cancellationToken)
    {
        var report = await reports.FindForUpdateAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);

        await accessPolicy.EnsureCanManageAccessAsync(report, cancellationToken);

        if (report.Status != "saved")
        {
            throw new ArgumentException("Сначала сохраните отчёт, чтобы поделиться ссылкой.", nameof(command));
        }

        var existing = await db.ReportShareLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.ReportId == report.Id && item.RevokedAt == null,
                cancellationToken);

        if (existing is not null)
        {
            return ReportShareLinkService.ToDto(existing);
        }

        var link = new ReportShareLink
        {
            Id = $"shl_{Guid.NewGuid():N}",
            ReportId = report.Id,
            Token = ReportShareLinkService.GenerateToken(),
            CreatedBy = currentUser.UserId,
            CreatedAt = timeProvider.GetUtcNow()
        };

        db.ReportShareLinks.Add(link);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return ReportShareLinkService.ToDto(link);
        }
        catch (DbUpdateException)
        {
            db.Entry(link).State = EntityState.Detached;
            var concurrent = await db.ReportShareLinks
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    item => item.ReportId == report.Id && item.RevokedAt == null,
                    cancellationToken);

            if (concurrent is not null)
            {
                return ReportShareLinkService.ToDto(concurrent);
            }

            throw;
        }
    }
}
