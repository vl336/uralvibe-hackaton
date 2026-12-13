using System.Collections.Concurrent;
using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Reports.Contracts;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Services;
using HrAssistant.Features.Reports.Validation;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Repositories;

internal sealed class ReportRepository(
    HrAssistantDbContext db,
    ICurrentUserContext currentUser,
    IAnalyticsAccessProvider access,
    IReportAccessPolicy accessPolicy)
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> RefreshLocks = new(StringComparer.Ordinal);

    private IQueryable<Report> ReportsWithPanels => db.Reports
        .Include(report => report.ReportPanels.OrderBy(panel => panel.Position))
        .Include(report => report.Favorites.Where(favorite => favorite.UserId == Guid.Parse(currentUser.UserId)));

    public async Task<Report> CreateAsync(string title, CancellationToken cancellationToken)
    {
        var report = await AddAsync(title, DateTimeOffset.UtcNow, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return report;
    }

    public async Task<Report> AddAsync(string title, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var report = new Report
        {
            Id = $"rpt_{Guid.NewGuid():N}",
            Title = title,
            OwnerId = currentUser.UserId,
            AccessScope = await access.RequireScopeKeyAsync(cancellationToken),
            Status = "saved",
            CreatedAt = now.UtcDateTime,
            UpdatedAt = now
        };
        db.Reports.Add(report);
        return report;
    }

    public Task<Report?> FindAsync(string reportId, CancellationToken cancellationToken) =>
        ReportsWithPanels.AsNoTracking()
            .Include(report => report.AccessGrants)
            .Include(report => report.Snapshots.OrderByDescending(snapshot => snapshot.SnapshotNo).Take(1))
            .SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    public Task<Report?> FindWithHistoryAsync(string reportId, CancellationToken cancellationToken) =>
        db.Reports.AsNoTracking()
            .Include(report => report.AccessGrants)
            .Include(report => report.Snapshots)
            .SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    public Task<Report?> FindForUpdateAsync(string reportId, CancellationToken cancellationToken) =>
        ReportsWithPanels
            .Include(report => report.AccessGrants)
            .Include(report => report.Snapshots.OrderByDescending(snapshot => snapshot.SnapshotNo).Take(1))
            .Include(report => report.Template)
            .SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    public async Task<ReportPanel?> FindPanelAsync(string reportId, string panelId, CancellationToken cancellationToken)
    {
        var panel = await db.ReportPanels.AsNoTracking().Include(p => p.Report)
            .SingleOrDefaultAsync(p => p.Id == panelId && p.ReportId == reportId, cancellationToken);
        if (panel?.Report is not { } report)
        {
            return null;
        }

        var rights = await accessPolicy.EvaluateAsync(report, cancellationToken);
        return rights.Capabilities.CanRefresh ? panel : null;
    }

    public async Task<Report?> FindByResultAsync(string resultId, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        return await ReportsWithPanels
            .Include(report => report.Snapshots.OrderByDescending(snapshot => snapshot.SnapshotNo).Take(1))
            .Include(report => report.Template)
            .SingleOrDefaultAsync(report => report.OwnerId == currentUser.UserId
                && report.ResultId == resultId && report.AccessScope == scopeKey,
                cancellationToken);
    }

    public async Task<Report?> FindForDashboardAsync(
        Guid conversationId, string? reportId, string[] resultIds, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var reports = db.Reports.Where(report => report.OwnerId == currentUser.UserId
            && report.AccessScope == scopeKey && report.ConversationId == conversationId && report.ResultId != null);
        if (reportId is not null)
        {
            return await reports.SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);
        }

        return await reports.Where(report => report.Status == "saved" || resultIds.Contains(report.ResultId))
            .OrderByDescending(report => report.Status == "saved")
            .ThenByDescending(report => report.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task ApplyDraftViewAsync(Report report, ReportViewConfig config, CancellationToken cancellationToken)
    {
        if (config.ChartOrder is not null || config.FullWidthChartIds is not null || config.ChartViews is not null)
        {
            var snapshot = await db.ReportSnapshots.AsNoTracking().Where(item => item.ReportId == report.Id)
                .OrderByDescending(item => item.SnapshotNo)
                .FirstOrDefaultAsync(cancellationToken);
            ChartLayoutValidator.Validate(config, snapshot);
        }

        ApplyReportOverrides(report, null, config.DefaultTab, config);
    }

    public static void MarkSaved(Report report, DateTimeOffset updatedAt)
    {
        report.Status = "saved";
        report.Version++;
        report.UpdatedAt = updatedAt;
    }

    public async Task SaveAsync(Report report, DateTimeOffset updatedAt, CancellationToken cancellationToken)
    {
        MarkSaved(report, updatedAt);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ReportConcurrencyException(report.Id);
        }
    }

    public async Task<ReportPanel?> AppendAsync(
        string reportId, SavedChart chart, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var ownerId = currentUser.UserId;
        var report = db.Database.IsNpgsql()
            ? await db.Reports.FromSql($"""
                SELECT * FROM public.reports
                WHERE id = {reportId} AND owner_id = {ownerId}
                FOR UPDATE
                """).AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Reports.AsNoTracking()
                .SingleOrDefaultAsync(r => r.Id == reportId && r.OwnerId == ownerId, cancellationToken);

        if (report is null || !(await accessPolicy.EvaluateAsync(report, cancellationToken)).Capabilities.CanEdit)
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
            await LockReportForUpdateAsync(reportId, cancellationToken);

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
        catch (DbUpdateConcurrencyException)
        {
            throw new ReportConcurrencyException(reportId);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ApplyResultAndSaveAsync(
        Report report,
        string? resultId,
        string? title,
        string? viewMode,
        ReportViewConfig? viewConfig,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken)
    {
        var trimmedResultId = resultId?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedResultId) || string.Equals(report.ResultId, trimmedResultId, StringComparison.Ordinal))
        {
            ChartLayoutValidator.Validate(viewConfig, report.Snapshots.MaxBy(snapshot => snapshot.SnapshotNo));
            ApplyReportOverrides(report, title, viewMode, viewConfig);
            await SaveAsync(report, updatedAt, cancellationToken);
            return;
        }

        var gate = RefreshLocks.GetOrAdd(report.Id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            // Сериализуем параллельные обновления одного отчёта в PostgreSQL через FOR UPDATE.
            await LockReportForUpdateAsync(report.Id, cancellationToken);

            var sourceReport = await FindByResultAsync(trimmedResultId, cancellationToken);
            if (sourceReport is null
                || !string.Equals(sourceReport.Status, "draft", StringComparison.Ordinal)
                || sourceReport.Template is null
                || sourceReport.Snapshots.Count == 0)
            {
                throw new ReportDataUnavailableException();
            }

            var latestSourceSnapshot = sourceReport.Snapshots
                .OrderByDescending(snapshot => snapshot.SnapshotNo)
                .First();
            ChartLayoutValidator.Validate(viewConfig, latestSourceSnapshot);

            // Сначала удаляем авто-черновик и сбрасываем в БД, чтобы освободить уникальный индекс ux_reports_result_id.
            db.Reports.Remove(sourceReport);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ReportConcurrencyException(report.Id);
            }

            report.ResultId = sourceReport.ResultId;
            report.SourceText = sourceReport.SourceText;
            report.ChartSpec = sourceReport.ChartSpec;
            report.DataScope = sourceReport.DataScope;
            report.ConversationId = sourceReport.ConversationId;
            report.SourceRunId = sourceReport.SourceRunId;
            report.ViewMode = sourceReport.ViewMode;
            report.ViewConfig = sourceReport.ViewConfig;

            if (report.ReportPanels.Count > 0)
            {
                db.ReportPanels.RemoveRange(report.ReportPanels);
                report.ReportPanels.Clear();
            }

            if (report.Template is null)
            {
                var template = new ReportTemplate
                {
                    Id = $"tpl_{Guid.NewGuid():N}",
                    ReportId = report.Id,
                    DataSetId = sourceReport.Template.DataSetId,
                    SourceId = sourceReport.Template.SourceId,
                    Sql = sourceReport.Template.Sql,
                    ChartSpec = sourceReport.Template.ChartSpec,
                    CreatedAt = updatedAt
                };
                db.ReportTemplates.Add(template);
                report.Template = template;
            }
            else
            {
                report.Template.DataSetId = sourceReport.Template.DataSetId;
                report.Template.SourceId = sourceReport.Template.SourceId;
                report.Template.Sql = sourceReport.Template.Sql;
                report.Template.ChartSpec = sourceReport.Template.ChartSpec;
            }

            var maxSnapshotNo = await db.ReportSnapshots
                .Where(s => s.ReportId == report.Id)
                .MaxAsync(s => (int?)s.SnapshotNo, cancellationToken) ?? 0;

            var newSnapshot = new ReportSnapshot
            {
                Id = $"snp_{Guid.NewGuid():N}",
                ReportId = report.Id,
                SnapshotNo = maxSnapshotNo + 1,
                ColumnsJson = latestSourceSnapshot.ColumnsJson,
                RowsJson = latestSourceSnapshot.RowsJson,
                ChartsJson = latestSourceSnapshot.ChartsJson,
                Truncated = latestSourceSnapshot.Truncated,
                Sql = latestSourceSnapshot.Sql,
                CreatedAt = updatedAt
            };
            db.ReportSnapshots.Add(newSnapshot);
            report.Snapshots.Add(newSnapshot);

            ApplyReportOverrides(report, title, viewMode, viewConfig);
            await SaveAsync(report, updatedAt, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private static void ApplyReportOverrides(Report report, string? title, string? viewMode, ReportViewConfig? viewConfig)
    {
        if (title is not null)
        {
            report.Title = title;
        }

        if (viewMode is not null)
        {
            report.ViewMode = viewMode;
        }

        if (viewConfig is not null)
        {
            report.ViewConfig = JsonSerializer.Serialize(viewConfig, JsonSerializerOptions.Web);
        }
    }

    private Task LockReportForUpdateAsync(string reportId, CancellationToken cancellationToken) =>
        db.Database.IsNpgsql()
            ? db.Reports.FromSql($"""
                SELECT * FROM public.reports
                WHERE id = {reportId}
                FOR UPDATE
                """).AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : Task.CompletedTask;
}
