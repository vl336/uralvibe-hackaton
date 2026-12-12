using System.ComponentModel;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal sealed class QueryAnalyticsTool(SqlQueryExecutor executor)
{
    public async Task<ToolExecutionResult> ExecuteAsync(
        [Description("ID одной метрики каталога.")] string metric_id,
        [Description("ID разрезов для группировки, без группировки [].")] string[] group_by,
        [Description("Фильтры field и value, объединяются через И. Без фильтров [].")] AnalyticsFilter[] filters,
        [Description("Начало периода YYYY-MM-DD либо null.")] string? start_date,
        [Description("Конец периода или дата среза YYYY-MM-DD, последний срез — null.")] string? end_date,
        [Description("Сколько крупнейших групп оставить, иначе null.")] int? top,
        ToolExecutionContext context,
        CancellationToken cancellationToken)
    {
        var plan = new AnalyticsPlan(metric_id, group_by, filters, start_date, end_date, top);
        var result = await executor.ExecuteAsync(plan, context.Access, cancellationToken);
        if (result.DataSet is not { } dataSet)
        {
            return ToolExecutionResult.Failure(result.Error ?? "Запрос не вернул набор данных.");
        }

        context.ExecutedSql.Add(dataSet.Sql);
        return new ToolExecutionResult(new { dataSetId = dataSet.DataSetId, data = dataSet }, dataSet);
    }
}
