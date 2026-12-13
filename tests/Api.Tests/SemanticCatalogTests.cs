using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Services;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using Xunit;

namespace Api.Tests;

public sealed class SemanticCatalogTests
{
    [Fact]
    public void CatalogMatchesSyntheticTablesViewsAndColumns()
    {
        var catalog = new SemanticCatalog(Options.Create(new DatabaseConfig()));
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(AppContext.BaseDirectory, "Data", "hr_synthetic.sqlite"),
            Mode = SqliteOpenMode.ReadOnly
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.name, c.name, c.type
            FROM sqlite_schema s JOIN pragma_table_info(s.name) c
            WHERE s.type IN ('table', 'view') AND s.name NOT LIKE 'sqlite_%'
            """;
        using var rows = command.ExecuteReader();
        var fields = new Dictionary<string, string>();
        while (rows.Read())
        {
            fields.Add($"{rows.GetString(0)}.{rows.GetString(1)}", rows.GetString(2));
        }

        Assert.NotEmpty(fields);
        foreach (var (table, entity) in catalog.Tables)
        {
            foreach (var (column, field) in entity.Fields("columns"))
            {
                var key = $"{table}.{column}";
                Assert.True(fields.Remove(key, out var type), key);
                // SQLite оставляет тип вычисляемого столбца представления пустым.
                if (type.Length > 0) Assert.Equal(type, field?.AsObject().Text("sql_type"));
            }
        }
        Assert.Empty(fields);
    }

    [Fact]
    public void RelationshipsAndMetricsReferToKnownFieldsAndSources()
    {
        var catalog = new SemanticCatalog(Options.Create(new DatabaseConfig()));
        var fields = catalog.Tables.SelectMany(table => table.Value.Fields("columns")
            .Select(column => $"{table.Key}.{column.Key}")).ToHashSet();
        foreach (var link in catalog.Relationships.Values)
        {
            Assert.Contains(link.Text("from"), fields);
            Assert.Contains(link.Text("to"), fields);
        }
        foreach (var metric in catalog.Metrics.Values)
        {
            Assert.False(string.IsNullOrWhiteSpace(metric.Text("formula")));
            Assert.All(metric.Values("source_entities"), key => Assert.Contains(key, catalog.Tables.Keys));
            Assert.All(metric.Values("dimensions"), key => Assert.Contains(key, catalog.Dimensions.Keys));
            Assert.All(metric.Values("relationship_refs"), key => Assert.Contains(key, catalog.Relationships.Keys));
            Assert.All(metric.Values("metric_dependencies"), key => Assert.Contains(key, catalog.Metrics.Keys));
        }
    }
}
