using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Repositories;

internal sealed class ReportRepository(HrAssistantDbContext db, LocalWorkspace workspace)
{
    public async Task<Report> CreateAsync(string title, CancellationToken cancellationToken)
    {
        var report = new Report { Id = $"rpt_{Guid.NewGuid():N}", Title = title, OwnerId = workspace.OwnerId };
        db.Reports.Add(report);
        await db.SaveChangesAsync(cancellationToken);
        return report;
    }

    public Task<Report?> FindAsync(string reportId, CancellationToken cancellationToken) =>
        db.Reports.AsNoTracking()
            .Include(report => report.ReportPanels.OrderBy(panel => panel.Position))
            .SingleOrDefaultAsync(report => report.Id == reportId && report.OwnerId == workspace.OwnerId,
                cancellationToken);

    public Task<ReportPanel?> FindPanelAsync(string reportId, string panelId, CancellationToken cancellationToken) =>
        db.ReportPanels.AsNoTracking()
            .SingleOrDefaultAsync(panel => panel.Id == panelId && panel.ReportId == reportId
                && panel.Report != null && panel.Report.OwnerId == workspace.OwnerId, cancellationToken);

    public async Task<ReportPanel?> AppendAsync(
        string reportId, SavedChart chart, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Сериализуем добавления в один отчёт до вычисления следующей позиции.
        var report = await db.Reports.FromSql($"""
            SELECT * FROM public.reports
            WHERE id = {reportId} AND owner_id = {workspace.OwnerId}
            FOR UPDATE
            """).AsNoTracking().SingleOrDefaultAsync(cancellationToken);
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
}
