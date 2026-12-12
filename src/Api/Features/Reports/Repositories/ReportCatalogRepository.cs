using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Reports.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Repositories;

internal sealed class ReportCatalogRepository(HrAssistantDbContext db, ICurrentUserContext user)
{
    private IQueryable<Report> SavedReports => db.Reports.AsNoTracking()
        .Where(report => report.Status == "saved")
        .Include(report => report.AccessGrants.Where(grant => grant.UserId == user.UserId));

    public Task<List<ReportCatalogEntry>> ListAsync(bool shared, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(user.UserId);
        var reports = shared
            ? SavedReports.Where(report => report.OwnerId != user.UserId
                && report.AccessGrants.Any(grant => grant.UserId == user.UserId && grant.Permission == "viewer"))
            : SavedReports.Where(report => report.OwnerId == user.UserId);

        return reports.Select(report => new ReportCatalogEntry(
            report,
            report.ChartSpec != null || report.ReportPanels.Any(),
            report.Snapshots.OrderByDescending(snapshot => snapshot.SnapshotNo)
                .Select(snapshot => (int?)snapshot.RowCount).FirstOrDefault(),
            db.ReportFavorites.Any(favorite => favorite.UserId == userId && favorite.ReportId == report.Id)))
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
