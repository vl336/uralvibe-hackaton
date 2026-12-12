
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record SqlQueryResult(QueryDataSet? DataSet, string? Error, string? ExecutedSql = null, Clarification? Clarification = null)
{
    public static SqlQueryResult Success(QueryDataSet dataSet) => new(dataSet, null);

    public static SqlQueryResult Failure(string error) => new(null, error);
}
