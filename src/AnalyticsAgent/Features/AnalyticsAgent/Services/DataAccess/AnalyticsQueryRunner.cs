using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class AnalyticsQueryRunner(
    SemanticCatalog catalog,
    SqlQueryExecutor executor,
    IOptions<DatabaseConfig> config) : IAnalyticsQueryRunner
{
    public async Task<QueryDataSet> ExecuteAsync(string sourceId, string sql, CancellationToken cancellationToken)
    {
        if (!string.Equals(sourceId, config.Value.SourceId, StringComparison.Ordinal))
        {
            throw new AgentException("Источник сохранённого запроса недоступен.", 403);
        }

        var schema = new QuerySchema();
        foreach (var table in catalog.Tables.Values)
        {
            schema.Include(config.Value.AllowedSchemas, table);
        }

        var result = await executor.ExecuteAsync(sql, schema, cancellationToken);
        return result.DataSet ?? throw new AgentException(
            "Не удалось обновить данные панели. Проверьте совместимость сохранённого запроса с текущей схемой.", 409);
    }
}
