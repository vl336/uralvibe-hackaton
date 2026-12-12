using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Exceptions;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Validation;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class SqlQueryExecutor(
    ConnectionFactory connectionFactory,
    SqlQueryResultReader resultReader,
    IOptions<DatabaseConfig> configOptions,
    ILogger<SqlQueryExecutor> logger)
{
    private readonly DatabaseConfig config = configOptions.Value;

    public async Task<SqlQueryResult> ExecuteAsync(
        string sql,
        QuerySchema schema,
        CancellationToken cancellationToken)
    {
        string safeSql;
        try
        {
            safeSql = SqlQueryValidator.Validate(sql, schema);
        }
        catch (SqlValidationException exception)
        {
            return SqlQueryResult.Failure(exception.Message);
        }

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        try
        {
            await using var transaction = await connectionFactory.BeginReadOnlyAsync(connection, cancellationToken);
            var boundedSql = $"""
                SELECT *
                FROM (
                    {safeSql}
                ) AS "analytics_agent_result"
                LIMIT {config.MaxRows + 1}
                """;
            await using var command = new NpgsqlCommand(boundedSql, connection, transaction)
            {
                CommandTimeout = config.CommandTimeoutSeconds
            };
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var result = await resultReader.ReadAsync(reader, safeSql, cancellationToken);
            return result with { ExecutedSql = safeSql };
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.QueryCanceled)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new AgentException(
                "Превышено время выполнения SQL-запроса.",
                504,
                exception);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.InsufficientPrivilege)
        {
            throw new AgentException("Нет доступа к данным аналитического запроса.", 403, exception);
        }
        catch (PostgresException exception)
            when (exception.SqlState == PostgresErrorCodes.LockNotAvailable
                || exception.SqlState.StartsWith("08", StringComparison.Ordinal))
        {
            logger.LogWarning("Аналитическая база не выполнила SQL-запрос. Код PostgreSQL: {SqlState}.", exception.SqlState);
            throw new AgentException(
                "Аналитическая база не смогла выполнить SQL-запрос.",
                innerException: exception);
        }
        catch (PostgresException exception)
        {
            logger.LogWarning("PostgreSQL отклонил SQL-запрос. Код ошибки: {SqlState}.", exception.SqlState);
            return SqlQueryResult.Failure(DescribeQueryError(exception.SqlState));
        }
        catch (NpgsqlException exception) when (exception.InnerException is TimeoutException)
        {
            throw new AgentException(
                "Превышено время чтения результата SQL-запроса.",
                504,
                exception);
        }
        catch (NpgsqlException exception)
        {
            logger.LogError(exception, "Сбой при выполнении запроса к аналитической базе.");
            throw new AgentException(
                "Аналитическая база PostgreSQL стала недоступна во время запроса.",
                innerException: exception);
        }
    }

    private static string DescribeQueryError(string sqlState) => sqlState switch
    {
        PostgresErrorCodes.UndefinedColumn => "Столбец недоступен. Сверьте его имя со схемой и областью видимости.",
        PostgresErrorCodes.AmbiguousColumn => "Имя столбца неоднозначно. Укажите алиас источника.",
        PostgresErrorCodes.UndefinedFunction => "Функция отсутствует для выбранных типов аргументов.",
        PostgresErrorCodes.GroupingError => "Сверьте выражения SELECT с GROUP BY и агрегатными функциями.",
        _ => $"PostgreSQL отклонил SQL-запрос. Проверьте выражения и типы значений. Код: {sqlState}."
    };
}
