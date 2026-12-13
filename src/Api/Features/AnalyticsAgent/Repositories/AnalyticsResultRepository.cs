using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.AnalyticsAgent.Repositories;

internal sealed class AnalyticsResultRepository(
    HrAssistantDbContext db,
    ICurrentUserContext currentUser,
    IAnalyticsAccessProvider access) : IResultChartReader
{
    private IQueryable<AnalyticsResult> Owned(string resultId, string scopeKey) =>
        db.AnalyticsResults.Where(result => result.Id == resultId
            && result.OwnerId == currentUser.UserId && result.AccessScope == scopeKey);

    public async Task<SavedResult?> FindResultAsync(string resultId, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        return await Owned(resultId, scopeKey)
            .Select(result => new SavedResult(result.SuggestedReportTitle))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<SavedChart?> FindAsync(string resultId, string chartId, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        return await Charts(resultId, scopeKey, chartId).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SavedChart>> ListAsync(string resultId, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        return await Charts(resultId, scopeKey).ToListAsync(cancellationToken);
    }

    private IQueryable<SavedChart> Charts(string resultId, string scopeKey, string? chartId = null) =>
        Owned(resultId, scopeKey)
            .SelectMany(result => result.ResultCharts)
            .Where(chart => chartId == null || chart.Id == chartId)
            .OrderBy(chart => chart.Position)
            .Select(chart => new SavedChart(chart.Id, chart.DataSetId, chart.ChartSpec, chart.SourceId, chart.Sql));
}
