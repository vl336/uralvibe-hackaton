using System.ComponentModel;
using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Constants;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal sealed class SemanticTools(SemanticCatalog catalog, IOptions<DatabaseConfig> config)
{
    public object GetSqlInstructions() => new
    {
        instructions = SqlInstructions.PostgreSql,
        allowed_schemas = config.Value.AllowedSchemas,
        tables = catalog.Tables.Values.Select(table => new
        {
            name = table.Text("physical_name"),
            description = table.Text("business_name")
        }),
        metrics = catalog.Metrics.Keys
    };

    public object GetDatabaseSchema() => new
    {
        tables = catalog.Tables.Values.Select(table => Project(table,
            "id", "physical_name", "entity_type", "business_name", "synonyms", "business_semantics",
            "description", "grain", "primary_key", "required_rule_ids", "dictionary")),
        relationships = catalog.Relationships.Values,
        dimensions = catalog.Dimensions.Values,
        metrics = catalog.Metrics.Values.Select(metric => Project(metric,
            "id", "business_name", "synonyms", "description", "unit", "source_entities", "required_rule_ids")),
        required_rules = catalog.RulesFor("get_database_schema",
            [.. catalog.Tables.Values, .. catalog.Relationships.Values, .. catalog.Dimensions.Values, .. catalog.Metrics.Values])
    };

    public ToolExecutionResult GetTableSchema(
        [Description("Точный ID или физическое имя таблицы без схемы.")] string table_name,
        ToolExecutionContext context)
    {
        var name = table_name?.Trim();
        var table = catalog.Tables.Values.FirstOrDefault(entry =>
            entry.Text("id").Equals(name, StringComparison.OrdinalIgnoreCase)
            || entry.Text("physical_name").Equals(name, StringComparison.OrdinalIgnoreCase));
        if (table is null)
        {
            return Unknown("unknown_table", table_name, catalog.Tables.Keys);
        }

        var physicalName = table.Text("physical_name");
        context.Schema.Include(config.Value.AllowedSchemas, physicalName, table.Fields("columns").Select(c => c.Key));
        var prefix = physicalName + ".";
        var relationships = catalog.Relationships.Values.Where(link =>
            link.Text("from").StartsWith(prefix, StringComparison.Ordinal)
            || link.Text("to").StartsWith(prefix, StringComparison.Ordinal)).ToArray();
        var dimensions = catalog.Dimensions.Values.Where(dimension =>
            dimension.Values("sources").Any(column => column.StartsWith(prefix, StringComparison.Ordinal))).ToArray();

        return new ToolExecutionResult(new
        {
            table,
            relationships,
            dimensions,
            required_rules = catalog.RulesFor("get_table_schema", [table, .. relationships, .. dimensions])
        });
    }

    public ToolExecutionResult GetMetric([Description("Точный ID метрики из каталога.")] string metric_id)
    {
        if (string.IsNullOrWhiteSpace(metric_id) || !catalog.Metrics.TryGetValue(metric_id, out var metric))
        {
            return Unknown("unknown_metric", metric_id, catalog.Metrics.Keys);
        }

        var dependencies = metric.Values("metric_dependencies").Select(id => catalog.Metrics[id]).ToArray();
        var relationships = dependencies.Prepend(metric)
            .SelectMany(item => item.Values("relationship_refs"))
            .Distinct()
            .Select(id => catalog.Relationships[id]).ToArray();
        var dimensions = metric.Values("dimensions").Select(id => catalog.Dimensions[id]).ToArray();

        return new ToolExecutionResult(new
        {
            metric,
            metric_dependencies = metric["metric_dependencies"],
            relationships,
            dimensions,
            required_rules = catalog.RulesFor("get_metric", [metric, .. dependencies, .. relationships, .. dimensions])
        });
    }

    private static Dictionary<string, JsonNode?> Project(JsonObject entry, params string[] fields) =>
        entry.Where(field => fields.Contains(field.Key)).ToDictionary();

    private static ToolExecutionResult Unknown(string code, string? input, IEnumerable<string> available) =>
        new(new { error = new { code, input, available } }, Succeeded: false);
}
