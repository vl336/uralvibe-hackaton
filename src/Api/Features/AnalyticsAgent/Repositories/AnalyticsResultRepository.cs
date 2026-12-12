using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.AnalyticsAgent.Repositories;

internal sealed class AnalyticsResultRepository(
    HrAssistantDbContext db,
    ICurrentUserContext currentUser) : IResultChartReader
{
    public async Task SaveAsync(AnalyticsResult result, CancellationToken cancellationToken)
    {
        db.AnalyticsResults.Add(result);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<SavedResult?> FindResultAsync(string resultId, CancellationToken cancellationToken)
    {
        var ownerId = currentUser.UserId;
        return db.AnalyticsResults
            .Where(result => result.Id == resultId && result.OwnerId == ownerId)
            .Select(result => new SavedResult(result.SuggestedReportTitle))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<SavedChart?> FindAsync(string resultId, string chartId, CancellationToken cancellationToken)
    {
        var ownerId = currentUser.UserId;
        return db.ResultCharts
            .Where(chart => chart.Id == chartId && chart.ResultId == resultId
                && chart.Result != null && chart.Result.OwnerId == ownerId)
            .Select(chart => new SavedChart(chart.ChartSpec, chart.SourceId, chart.Sql))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
