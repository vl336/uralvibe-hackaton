using System.Text.Json;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Exceptions;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Validation;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using SQLitePCL;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class SqlQueryExecutor(
    ConnectionFactory connectionFactory,
    SemanticCatalog catalog,
    SqlQueryResultReader resultReader,
    IOptions<DatabaseConfig> configOptions,
    ILogger<SqlQueryExecutor> logger)
{
    public async Task<SqlQueryResult> ExecuteAsync(
        AnalyticsPlan plan,
        AnalyticsAccess access,
        CancellationToken cancellationToken)
    {
        try
        {
            AnalyticsPlanValidator.Validate(plan, catalog, access);
            var schema = new QuerySchema();
            foreach (var table in catalog.Tables.Values)
            {
                schema.Include(table, access, plan.Metric);
            }

            using var connection = connectionFactory.Open(cancellationToken);
            using var command = connection.CreateCommand();
            var parameters = new QueryParameters(command);
            command.CommandText = new AggregateQueryBuilder(plan, access, parameters).Build(configOptions.Value.MaxRows);
            new SqlQueryValidator(schema, catalog).Validate(command);
            using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var sql = parameters.DisplaySql();
            var result = await resultReader.ReadAsync(reader, sql, plan.Metric, cancellationToken);
            return result.DataSet is { } dataSet
                ? result with { ExecutedSql = sql, DataSet = dataSet with { RefreshPlan = JsonSerializer.Serialize(plan) } }
                : result;
        }
        catch (SqlValidationException exception)
        {
            return SqlQueryResult.Failure(exception.Message);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == raw.SQLITE_INTERRUPT)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new AgentException("Превышено время выполнения SQL-запроса.", 504, exception);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == raw.SQLITE_AUTH)
        {
            throw new AgentException("Роль не разрешает доступ к источнику или полям этого показателя.", 403);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is raw.SQLITE_ERROR or raw.SQLITE_TOOBIG)
        {
            return SqlQueryResult.Failure("SQLite отклонила запрос. Проверьте синтаксис, имена столбцов и размер данных.");
        }
        catch (SqliteException exception)
        {
            logger.LogError(exception, "Не удалось прочитать аналитическую базу SQLite.");
            throw new AgentException("Аналитическая база SQLite недоступна.", innerException: exception);
        }
    }
}
