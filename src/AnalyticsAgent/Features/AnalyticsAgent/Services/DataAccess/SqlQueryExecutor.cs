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
        string sql,
        QuerySchema schema,
        CancellationToken cancellationToken)
    {
        try
        {
            var normalized = SqlQueryValidator.Normalize(sql);
            using var connection = connectionFactory.Open(cancellationToken);
            using var command = connection.CreateCommand();
            command.CommandText = $"""
                SELECT *
                FROM (
                    {normalized}
                ) AS analytics_agent_result
                LIMIT {configOptions.Value.MaxRows + 1}
                """;

            new SqlQueryValidator(schema, catalog).Validate(command);
            using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var result = await resultReader.ReadAsync(reader, normalized, cancellationToken);
            return result with { ExecutedSql = normalized };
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
            return SqlQueryResult.Failure(
                "Источник, столбец или функция недоступны. Вызовите get_table_schema для каждого источника.");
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
