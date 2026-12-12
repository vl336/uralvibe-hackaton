using System.Data;
using System.Globalization;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class ConnectionFactory(
    IOptions<DatabaseConfig> configOptions,
    ILogger<ConnectionFactory> logger)
{
    private readonly DatabaseConfig config = configOptions.Value;

    public async Task<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        ValidateConfig();
        var connection = new NpgsqlConnection(config.DatabaseConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch (NpgsqlException exception)
        {
            await connection.DisposeAsync();
            logger.LogError(exception, "Не удалось открыть подключение к аналитической базе.");
            throw new AgentException(
                "Аналитическая база PostgreSQL недоступна.",
                innerException: exception);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task<NpgsqlTransaction> BeginReadOnlyAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        var transaction = await connection.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

        try
        {
            await ConfigureTransactionAsync(connection, transaction, cancellationToken);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private async Task ConfigureTransactionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SET TRANSACTION READ ONLY;
            SET LOCAL search_path TO pg_catalog, pg_temp;
            SELECT set_config('statement_timeout', @statement_timeout, true),
                   set_config('lock_timeout', @lock_timeout, true)
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction)
        {
            CommandTimeout = config.CommandTimeoutSeconds
        };
        command.Parameters.AddWithValue("statement_timeout", Milliseconds(config.StatementTimeoutMilliseconds));
        command.Parameters.AddWithValue("lock_timeout", Milliseconds(Math.Min(config.StatementTimeoutMilliseconds, 2_000)));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private void ValidateConfig()
    {
        if (string.IsNullOrWhiteSpace(config.SourceId))
        {
            throw new AgentException("Не указан идентификатор источника аналитики.");
        }

        if (string.IsNullOrWhiteSpace(config.DatabaseConnectionString))
        {
            throw new AgentException("Не настроено подключение к аналитической базе PostgreSQL.");
        }

        if (config.AllowedSchemas.Length == 0
            || config.AllowedSchemas.Any(schema =>
                string.IsNullOrWhiteSpace(schema)
                || schema.Equals("pg_catalog", StringComparison.OrdinalIgnoreCase)
                || schema.Equals("information_schema", StringComparison.OrdinalIgnoreCase)))
        {
            throw new AgentException("Укажите хотя бы одну пользовательскую схему PostgreSQL в AllowedSchemas.");
        }

        if (config.MaxRows is < 1 or > 1_000
            || config.MaxColumns is < 1 or > 200
            || config.MaxCellCharacters is < 1 or > 10_000
            || config.MaxQueryResultCharacters is < 1_000 or > 200_000
            || config.CommandTimeoutSeconds is < 1 or > 120
            || config.StatementTimeoutMilliseconds is < 100 or > 120_000)
        {
            throw new AgentException("Настройки аналитической базы PostgreSQL выходят за допустимые диапазоны.");
        }
    }

    private static string Milliseconds(int value) => value.ToString(CultureInfo.InvariantCulture) + "ms";
}
