using System.Collections.Concurrent;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Repositories;

internal sealed class ReportRepository(
    HrAssistantDbContext db,
    ICurrentUserContext currentUser)
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> RefreshLocks = new(StringComparer.Ordinal);

    public async Task<Report> CreateAsync(string title, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var report = new Report
        {
            Id = $"rpt_{Guid.NewGuid():N}",
            Title = title,
            OwnerId = currentUser.UserId,
            Status = "saved",
            CreatedAt = now.UtcDateTime,
            UpdatedAt = now
        };
        db.Reports.Add(report);
        await db.SaveChangesAsync(cancellationToken);
        return report;
    }

    public Task<Report?> FindAsync(string reportId, CancellationToken cancellationToken) =>
        db.Reports.AsNoTracking()
            .Include(report => report.ReportPanels.OrderBy(panel => panel.Position))
            .Include(report => report.AccessGrants)
            .Include(report => report.Snapshots)
            .SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    public Task<Report?> FindForUpdateAsync(string reportId, CancellationToken cancellationToken) =>
        db.Reports
            .Include(report => report.ReportPanels.OrderBy(panel => panel.Position))
            .Include(report => report.AccessGrants)
            .Include(report => report.Snapshots)
            .Include(report => report.Template)
            .SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    public Task<ReportPanel?> FindPanelAsync(string reportId, string panelId, CancellationToken cancellationToken) =>
        db.ReportPanels.AsNoTracking()
            .SingleOrDefaultAsync(panel => panel.Id == panelId && panel.ReportId == reportId
                && panel.Report != null
                && (panel.Report.OwnerId == currentUser.UserId || panel.Report.OwnerId == LocalWorkspace.LegacyOwnerId),
                cancellationToken);

    public async Task<ReportPanel?> AppendAsync(
        string reportId, SavedChart chart, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var ownerId = currentUser.UserId;
        var report = db.Database.IsNpgsql()
            ? await db.Reports.FromSql($"""
                SELECT * FROM public.reports
                WHERE id = {reportId} AND owner_id IN ({ownerId}, {LocalWorkspace.LegacyOwnerId})
                FOR UPDATE
                """).AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Reports.AsNoTracking()
                .SingleOrDefaultAsync(r => r.Id == reportId
                    && (r.OwnerId == ownerId || r.OwnerId == LocalWorkspace.LegacyOwnerId), cancellationToken);

        if (report is null)
        {
            return null;
        }

        var last = await db.ReportPanels.Where(panel => panel.ReportId == report.Id)
            .MaxAsync(panel => (int?)panel.Position, cancellationToken);
        var panel = new ReportPanel
        {
            Id = $"pnl_{Guid.NewGuid():N}",
            ReportId = report.Id,
            Position = (last ?? -1) + 1,
            ChartSpec = chart.ChartSpecJson,
            SourceId = chart.SourceId,
            Sql = chart.Sql
        };
        db.ReportPanels.Add(panel);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return panel;
    }

    public async Task<ReportSnapshot> AppendSnapshotSafeAsync(
        string reportId,
        Func<int, ReportSnapshot> snapshotFactory,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken)
    {
        var gate = RefreshLocks.GetOrAdd(reportId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            // Сериализуем параллельные обновления одного отчёта в PostgreSQL через FOR UPDATE.
            if (db.Database.IsNpgsql())
            {
                await db.Reports.FromSql($"""
                    SELECT * FROM public.reports
                    WHERE id = {reportId}
                    FOR UPDATE
                    """).AsNoTracking().SingleOrDefaultAsync(cancellationToken);
            }

            var maxSnapshotNo = await db.ReportSnapshots
                .Where(s => s.ReportId == reportId)
                .MaxAsync(s => (int?)s.SnapshotNo, cancellationToken) ?? 0;

            var snapshot = snapshotFactory(maxSnapshotNo + 1);
            db.ReportSnapshots.Add(snapshot);

            var trackedReport = await db.Reports.SingleOrDefaultAsync(r => r.Id == reportId, cancellationToken);
            if (trackedReport is not null)
            {
                trackedReport.UpdatedAt = updatedAt;
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return snapshot;
        }
        finally
        {
            gate.Release();
        }
    }
}
