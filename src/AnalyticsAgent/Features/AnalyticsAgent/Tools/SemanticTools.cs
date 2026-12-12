using System.ComponentModel;
using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Constants;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal sealed class SemanticTools(SemanticCatalog catalog)
{
    public ToolExecutionResult GetSqlInstructions() => new(new
    {
        instructions = SqlInstructions.Sqlite,
        allowed_schemas = new[] { "main" },
        tables = catalog.Tables.Values.Select(table => new
        {
            name = table.Text("physical_name"),
            description = table.Text("business_name")
        }),
        metrics = catalog.Metrics.ToDictionary(item => item.Key, item => item.Value.Text("business_name")),
        dimensions = catalog.Dimensions.ToDictionary(item => item.Key, item => item.Value.Text("business_name"))
    }, AnswerPayload: new { instructions = SqlInstructions.Sqlite });

    public ToolExecutionResult GetTableSchema(
        [Description("Точный ID или физическое имя таблицы без схемы.")] string table_name,
        ToolExecutionContext context)
    {
        var table = catalog.FindTable(table_name);
        if (table is null)
        {
            return Unknown("unknown_table", table_name, catalog.Tables.Keys);
        }

        context.Schema.Include(table);
        var rules = NewRules(context, "get_table_schema", [table]);
        return new ToolExecutionResult(new
        {
            table = table.Project("id", "physical_name", "business_name", "description", "grain",
                "primary_key", "unique_keys", "columns", "temporal_columns", "hierarchy_levels", "required_rule_ids"),
            required_rules = rules
        }, AnswerPayload: new
        {
            table = table.Project("physical_name", "business_name", "grain"),
            required_rules = rules
        });
    }

    public ToolExecutionResult GetMetric(
        [Description("ID показателя из metrics.")] string metric_id,
        ToolExecutionContext context)
    {
        if (string.IsNullOrWhiteSpace(metric_id) || !catalog.Metrics.TryGetValue(metric_id, out var metric))
        {
            return Unknown("unknown_metric", metric_id, catalog.Metrics.Keys);
        }

        var dependencies = metric.Values("metric_dependencies").Select(id => catalog.Metrics[id]).ToArray();
        return new ToolExecutionResult(new
        {
            metric = MetricDetails(metric),
            metric_dependencies = dependencies.Select(MetricDetails),
            required_rules = NewRules(context, "get_metric", [metric, .. dependencies])
        });
    }

    public ToolExecutionResult GetDimension(
        [Description("ID измерения из dimensions.")] string dimension_id,
        ToolExecutionContext context)
    {
        if (string.IsNullOrWhiteSpace(dimension_id) || !catalog.Dimensions.TryGetValue(dimension_id, out var dimension))
        {
            return Unknown("unknown_dimension", dimension_id, catalog.Dimensions.Keys);
        }

        var dictionary = dimension["dictionary_entity"]?.GetValue<string>();
        return new ToolExecutionResult(new
        {
            dimension,
            dictionary = dictionary is null ? null : catalog.Tables[dictionary]["dictionary"],
            required_rules = NewRules(context, "get_dimension", [dimension])
        });
    }

    public ToolExecutionResult GetRelationships(
        [Description("Имена связываемых таблиц и представлений. Для самосоединения укажи одну таблицу.")] string[] table_names,
        ToolExecutionContext context)
    {
        if (table_names is not { Length: > 0 })
        {
            return ToolExecutionResult.Failure("Укажите хотя бы одну таблицу в table_names.");
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in table_names)
        {
            if (catalog.FindTable(name) is not { } table)
            {
                return Unknown("unknown_table", name, catalog.Tables.Keys);
            }

            names.Add(table.Text("physical_name"));
        }

        var relationships = catalog.RelationshipsBetween(names);
        return new ToolExecutionResult(new
        {
            relationships,
            required_rules = NewRules(context, "get_relationships", relationships)
        });
    }

    private Dictionary<string, JsonNode?>[] NewRules(ToolExecutionContext context, string tool, JsonObject[] entries) =>
        catalog.RulesFor(tool, entries)
            .Where(rule => context.SentRuleIds.Add(rule.Text("id")))
            .Select(rule => rule.Project("id", "instruction", "sql_constraint"))
            .ToArray();

    private static Dictionary<string, JsonNode?> MetricDetails(JsonObject metric) =>
        metric.Project("id", "business_name", "description", "business_semantics", "formula", "unit",
            "source_entities", "dimensions", "aggregation", "additivity", "null_handling", "time_semantics",
            "filters", "constraints", "limitations", "privacy", "required_rule_ids");

    private static ToolExecutionResult Unknown(string code, string? input, IEnumerable<string> available) =>
        new(new { error = new { code, input, available } }, Succeeded: false);
}
