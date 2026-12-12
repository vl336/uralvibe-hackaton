using System.Text.Json;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.AnalyticsAgent.Helpers;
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
    public Task<SqlQueryResult> ExecuteAsync(
        AnalyticsPlan plan, ToolExecutionContext context, CancellationToken cancellationToken) =>
        ExecuteAsync(plan, context.Access, cancellationToken, context.AllowMetricQueries);

    public async Task<SqlQueryResult> ExecuteAsync(
        AnalyticsPlan plan,
        AnalyticsAccess access,
        CancellationToken cancellationToken,
        bool allowMetricQueries = true)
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
            if (plan.ResolveOrganization && await IsAmbiguousAsync(plan, access, schema, connection, cancellationToken))
                return new SqlQueryResult(null, null, Clarification: "Какое предприятие и подразделение вы имеете в виду?");
            if (!allowMetricQueries)
            {
                throw new MetricQueryBlockedException();
            }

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

    private async Task<bool> IsAmbiguousAsync(AnalyticsPlan plan, AnalyticsAccess access, QuerySchema schema,
        SqliteConnection connection, CancellationToken token)
    {
        var path = plan.Filters.Where(f => f.Field is "division" or "enterprise" or "shop" or "unit").ToArray();
        if (!path.Any(f => f.Field is "shop" or "unit")) return false;

        using var command = connection.CreateCommand();
        var parameters = new QueryParameters(command);
        var predicates = new List<string> { QueryBreakdown.ScopePredicate(access, "org.ou_id", "org") };
        foreach (var filter in path)
        {
            var column = filter.Field switch
            {
                "division" => "div_name", "enterprise" => "ent_name", "shop" => "shop_name", _ => "ou_name"
            };
            predicates.Add($"org.{column} = {parameters.Bind(filter.Value)}");
        }
        if (plan.Metric == "open_vacancy_count")
            predicates.Add("org.is_actual = 1");
        else
        {
            var end = (plan.EndDate ?? plan.StartDate) is { } asOf ? parameters.Bind(asOf) : MetricSources.LatestDate;
            var start = plan.StartDate is null ? end : parameters.Bind(plan.StartDate);
            predicates.Add($"org.dt_beg <= {end} AND org.dt_end >= {start}");
        }
        var target = path.Any(f => f.Field == "unit") ? "org.ou_id" : "org.shop_ou_id";
        command.CommandText = $"""
            SELECT COUNT(*) FROM (
                SELECT DISTINCT {target} FROM v_org_path org WHERE {string.Join(" AND ", predicates)} LIMIT 2
            )
            """;
        new SqlQueryValidator(schema, catalog).Validate(command);
        return (long)(await command.ExecuteScalarAsync(token))! > 1;
    }
}
