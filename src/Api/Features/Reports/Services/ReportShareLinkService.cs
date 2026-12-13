using System.Security.Cryptography;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Helpers;
using HrAssistant.Features.Reports.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Services;

internal sealed class ReportShareLinkService(
    HrAssistantDbContext db,
    ICurrentUserContext currentUser,
    IReportAccessPolicy accessPolicy,
    TimeProvider timeProvider)
{
    public async Task<ReportAccessEvaluation> EvaluateWithShareTokenAsync(
        Report report,
        string? shareToken,
        CancellationToken cancellationToken)
    {
        var evaluation = await accessPolicy.EvaluateAsync(report, cancellationToken);
        if (shareToken is null || report.Status != "saved")
        {
            return evaluation;
        }

        if (!evaluation.CanRead && !await accessPolicy.IsScopePermittedAsync(report, cancellationToken))
        {
            return evaluation;
        }

        var normalizedToken = shareToken.Trim();
        var link = await db.ReportShareLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.ReportId == report.Id && item.Token == normalizedToken && item.RevokedAt == null,
                cancellationToken);

        if (link is null)
        {
            throw new ReportAccessDeniedException(report.Id, "Ссылка на отчёт недействительна или отозвана. Попросите владельца прислать новую.");
        }

        if (evaluation.CanRead) return evaluation;

        await EnsureViewerGrantAsync(report, link, cancellationToken);

        return new ReportAccessEvaluation(
            CanRead: true,
            new ReportCapabilitiesDto(
                CanEdit: false,
                CanRefresh: false,
                CanShare: false,
                CanViewSql: currentUser.CanViewSql));
    }

    public static string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static ReportShareLinkDto ToDto(ReportShareLink link) =>
        new(link.Token, ReportLinks.SharedWorkspace(link.ReportId, link.Token), link.CreatedAt);

    private async Task EnsureViewerGrantAsync(
        Report report,
        ReportShareLink link,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var alreadyGranted = report.AccessGrants.Any(grant =>
            string.Equals(grant.UserId, userId, StringComparison.Ordinal));
        if (alreadyGranted)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        if (db.Database.IsNpgsql())
        {
            const string viewer = "viewer";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO public.report_access (report_id, user_id, permission, granted_by, granted_at, share_link_id)
                VALUES ({report.Id}, {userId}, {viewer}, {link.CreatedBy}, {now}, {link.Id})
                ON CONFLICT (report_id, user_id) DO NOTHING
                """, cancellationToken);
            return;
        }

        var exists = await db.ReportAccess
            .AsNoTracking()
            .AnyAsync(grant => grant.ReportId == report.Id && grant.UserId == userId, cancellationToken);
        if (exists)
        {
            return;
        }

        db.ReportAccess.Add(new ReportAccess
        {
            ReportId = report.Id,
            UserId = userId,
            Permission = "viewer",
            GrantedBy = link.CreatedBy,
            GrantedAt = now,
            ShareLinkId = link.Id
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Идемпотентность при параллельном переходе по одной ссылке.
        }
    }
}
