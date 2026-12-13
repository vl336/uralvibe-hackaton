using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Reports.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Repositories;

internal sealed class ReportCatalogRepository(
    HrAssistantDbContext db,
    ICurrentUserContext user,
    IAnalyticsAccessProvider access)
{
    private IQueryable<Report> SavedReports => db.Reports.AsNoTracking()
        .Where(report => report.Status == "saved")
        .Include(report => report.AccessGrants.Where(grant => grant.UserId == user.UserId));

    public async Task<List<ReportCatalogEntry>> ListAsync(string scope, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(user.UserId);
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var favorites = db.ReportFavorites.Where(item => item.UserId == userId).Select(item => item.ReportId);
        var visible = SavedReports
            .Where(report => report.AccessScope == scopeKey)
            .Where(report => report.OwnerId == user.UserId
                || report.AccessGrants.Any(grant => grant.UserId == user.UserId && grant.Permission == "viewer"));
        var reports = scope switch
        {
            "owned" => visible.Where(report => report.OwnerId == user.UserId),
            "shared" => visible.Where(report => report.OwnerId != user.UserId),
            "favorites" => visible.Where(report => favorites.Contains(report.Id)),
            _ => throw new ArgumentOutOfRangeException(nameof(scope), "Неизвестный раздел отчётов.")
        };

        return await reports.Select(report => new ReportCatalogEntry(
            report,
            report.OwnerId == user.UserId ? "owned" : "shared",
            report.ChartSpec != null || report.ReportPanels.Any(),
            report.Snapshots.OrderByDescending(snapshot => snapshot.SnapshotNo)
                .Select(snapshot => (int?)snapshot.RowCount).FirstOrDefault(),
            scope == "favorites" || favorites.Contains(report.Id)))
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<string, string>> GetAuthorsAsync(
        IEnumerable<string> ownerIds, CancellationToken cancellationToken)
    {
        var ids = ownerIds.Where(id => Guid.TryParse(id, out _)).Select(Guid.Parse).Distinct().ToArray();
        return await db.UserAccounts.AsNoTracking().Where(account => ids.Contains(account.Id))
            .Select(account => new { account.Id, account.DisplayName })
            .ToDictionaryAsync(account => account.Id.ToString(), account => account.DisplayName, cancellationToken);
    }

    public Task<Report?> FindSavedAsync(string reportId, CancellationToken cancellationToken) =>
        SavedReports.SingleOrDefaultAsync(report => report.Id == reportId, cancellationToken);

    public async Task DeleteAsync(Report report, CancellationToken cancellationToken)
    {
        db.Reports.Remove(report);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task SetFavoriteAsync(string reportId, bool favorite, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(user.UserId);
        if (!favorite)
        {
            return db.ReportFavorites.Where(item => item.UserId == userId && item.ReportId == reportId)
                .ExecuteDeleteAsync(cancellationToken);
        }

        return db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO report_favorites (user_id, report_id)
            VALUES ({userId}, {reportId})
            ON CONFLICT (user_id, report_id) DO NOTHING
            """, cancellationToken);
    }
}
