namespace HrAssistant.Features.Common.Contracts;

public interface IAnalyticsQueryRunner
{
    Task<QueryDataSet> ExecuteAsync(string sourceId, string planJson, CancellationToken cancellationToken);
}
