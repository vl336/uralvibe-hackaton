using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.AnalyticsAgent.Repositories;

internal sealed class AnalyticsResultRepository(HrAssistantDbContext db, LocalWorkspace workspace) : IResultChartReader
{
    public Task<SavedResult?> FindResultAsync(string resultId, CancellationToken cancellationToken) =>
        db.AnalyticsResults
            .Where(result => result.Id == resultId
                && (result.OwnerId == workspace.OwnerId || result.OwnerId == LocalWorkspace.LegacyOwnerId))
            .Select(result => new SavedResult(result.SuggestedReportTitle))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<SavedChart?> FindAsync(string resultId, string chartId, CancellationToken cancellationToken) =>
        db.ResultCharts
            .Where(chart => chart.Id == chartId && chart.ResultId == resultId
                && chart.Result != null
                && (chart.Result.OwnerId == workspace.OwnerId || chart.Result.OwnerId == LocalWorkspace.LegacyOwnerId))
            .Select(chart => new SavedChart(chart.ChartSpec, chart.SourceId, chart.Sql))
            .SingleOrDefaultAsync(cancellationToken);
}
