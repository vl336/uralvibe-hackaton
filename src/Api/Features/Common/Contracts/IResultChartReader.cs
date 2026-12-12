namespace HrAssistant.Api.Features.Common.Contracts;

internal interface IResultChartReader
{
    Task<SavedChart?> FindAsync(string resultId, string chartId, CancellationToken cancellationToken);
}

internal sealed record SavedChart(string ChartSpecJson, string SourceId, string Sql);
