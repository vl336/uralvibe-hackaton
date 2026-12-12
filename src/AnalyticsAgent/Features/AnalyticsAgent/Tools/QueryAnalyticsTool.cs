using System.ComponentModel;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal sealed class QueryAnalyticsTool(SqlQueryExecutor queryExecutor)
{
    public async Task<ToolExecutionResult> ExecuteAsync(
        [Description("Один запрос PostgreSQL SELECT.")] string sql,
        ToolExecutionContext context,
        CancellationToken cancellationToken)
    {
        if (context.Schema.Relations.Count == 0)
        {
            return ToolExecutionResult.Failure("Сначала вызовите get_table_schema для каждого доступного источника запроса.");
        }

        if (string.IsNullOrWhiteSpace(sql))
        {
            return ToolExecutionResult.Failure("Передайте непустой строковый аргумент sql.");
        }

        var queryResult = await queryExecutor.ExecuteAsync(sql, context.Schema, cancellationToken);
        if (queryResult.ExecutedSql is { } executedSql)
        {
            context.ExecutedSql.Add(executedSql);
        }

        if (queryResult.DataSet is not { } dataSet)
        {
            return ToolExecutionResult.Failure(queryResult.Error ?? "Запрос не вернул набор данных.");
        }

        return new ToolExecutionResult(new { dataSetId = dataSet.DataSetId, data = dataSet }, dataSet);
    }
}
