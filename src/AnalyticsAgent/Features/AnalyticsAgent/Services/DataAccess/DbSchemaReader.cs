using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class DbSchemaReader(
    ConnectionFactory connectionFactory,
    IOptions<DatabaseConfig> configOptions,
    ILogger<DbSchemaReader> logger)
{
    private const int MaximumRelations = 200;

    private readonly DatabaseConfig config = configOptions.Value;

    public async Task<DbSchemaSnapshot> ReadAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT c.table_schema, c.table_name, c.column_name, c.data_type, c.is_nullable
            FROM information_schema.columns AS c
            INNER JOIN information_schema.tables AS t
                ON t.table_schema = c.table_schema
               AND t.table_name = c.table_name
            WHERE c.table_schema = ANY (@schemas)
              AND c.table_schema NOT IN ('pg_catalog', 'information_schema')
              AND (NOT @views_only OR t.table_type = 'VIEW')
            ORDER BY c.table_schema, c.table_name, c.ordinal_position
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        try
        {
            await using var transaction = await connectionFactory.BeginReadOnlyAsync(connection, cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection, transaction)
            {
                CommandTimeout = config.CommandTimeoutSeconds
            };
            command.Parameters.AddWithValue("schemas", config.AllowedSchemas);
            command.Parameters.AddWithValue("views_only", config.ViewsOnly);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var relations = await ReadRelationsAsync(reader, cancellationToken);
            if (relations.Count == 0)
            {
                throw new AgentException("В разрешённых схемах нет доступных аналитических источников.");
            }

            return new DbSchemaSnapshot(relations);
        }
        catch (NpgsqlException exception)
        {
            logger.LogWarning(exception, "Не удалось прочитать схему аналитической базы.");
            throw new AgentException(
                "Не удалось прочитать схему аналитической базы.",
                innerException: exception);
        }
    }

    private async Task<IReadOnlyDictionary<SchemaRelation, IReadOnlyList<SchemaColumn>>> ReadRelationsAsync(
        NpgsqlDataReader reader,
        CancellationToken cancellationToken)
    {
        var relations = new Dictionary<SchemaRelation, List<SchemaColumn>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var relation = new SchemaRelation(reader.GetString(0), reader.GetString(1));
            if (!relations.TryGetValue(relation, out var columns))
            {
                if (relations.Count == MaximumRelations)
                {
                    break;
                }

                columns = [];
                relations.Add(relation, columns);
            }

            if (columns.Count < config.MaxColumns)
            {
                columns.Add(new SchemaColumn(reader.GetString(2), reader.GetString(3), reader.GetString(4) == "YES"));
            }
        }

        return relations.ToDictionary(entry => entry.Key, entry => (IReadOnlyList<SchemaColumn>)entry.Value);
    }
}
