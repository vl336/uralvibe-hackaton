namespace HrAssistant.Api.Features.Common.Contracts;

internal interface IResultChartReader
{
    Task<SavedResult?> FindResultAsync(string resultId, CancellationToken cancellationToken);

    Task<SavedChart?> FindAsync(string resultId, string chartId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SavedChart>> ListAsync(string resultId, CancellationToken cancellationToken);
}

internal sealed record SavedResult(string? SuggestedReportTitle);

internal sealed record SavedChart(string Id, string DataSetId, string ChartSpecJson, string SourceId, string Sql);
