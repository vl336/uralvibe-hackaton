using System.ComponentModel;
using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Constants;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Validation;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal sealed class SemanticTools(SemanticCatalog catalog)
{
    public ToolExecutionResult GetSqlInstructions(ToolExecutionContext context) => new(new
    {
        instructions = SqlInstructions.Sqlite,
        allowed_schemas = new[] { "main" },
        tables = catalog.Tables.Values.Where(table => context.Access.Grants.Count == 0
            || context.Access.Grants.Any(g => g.SourceKey == table.Text("physical_name"))).Select(table => new
        {
            name = table.Text("physical_name"),
            description = table.Text("business_name")
        }),
        metrics = catalog.Metrics.Where(m => AnalyticsPlanValidator.AllowsMetric(context.Access, m.Key))
            .ToDictionary(item => item.Key, item => item.Value.Text("business_name")),
        dimensions = catalog.Dimensions.ToDictionary(item => item.Key, item => item.Value.Text("business_name"))
    }, AnswerPayload: new { instructions = SqlInstructions.Sqlite });

    public ToolExecutionResult GetTableSchema(
        [Description("Точный ID или физическое имя таблицы без схемы.")] string table_name,
        ToolExecutionContext context)
    {
        var table = catalog.FindTable(table_name);
        if (table is null)
        {
            return Unknown("unknown_table", table_name, AllowedTableNames(context));
        }

        var physicalName = table.Text("physical_name");
        var grant = context.Access.Grants.Count == 0
            ? null
            : context.Access.Grants.FirstOrDefault(g => g.SourceKey == physicalName);
        if (context.Access.Grants.Count != 0 && grant is null)
        {
            return Unknown("unknown_table", table_name, AllowedTableNames(context));
        }

        var visible = table.Project("id", "physical_name", "business_name", "grain", "temporal_columns", "hierarchy_levels");
        var columns = table.Fields("columns").DeepClone().AsObject();
        foreach (var field in new[] { "fio", "email", "tab_num", "emp_id", "birth_dt", "salary", "avg_sal", "asg_id", "mv_id" })
        {
            columns.Remove(field);
        }
        if (grant is not null)
        {
            foreach (var key in columns.Select(c => c.Key).ToArray())
            {
                if (!grant.AllowedColumns.Contains(key))
                {
                    columns.Remove(key);
                }
            }
        }
        if (!context.Access.AllOrganizations && physicalName == "v_org_path")
        {
            if (columns["ent_name"] is JsonObject entName) entName.Remove("aliases");
            if (columns["div_name"] is JsonObject divName) divName.Remove("allowed_values");
        }

        visible["columns"] = columns;
        var rules = NewRules(context, "get_table_schema", [table]);
        return new ToolExecutionResult(new
        {
            table = visible,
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
        if (string.IsNullOrWhiteSpace(metric_id)
            || !catalog.Metrics.TryGetValue(metric_id, out var metric)
            || !AnalyticsPlanValidator.AllowsMetric(context.Access, metric_id))
        {
            return Unknown("unknown_metric", metric_id,
                catalog.Metrics.Keys.Where(id => AnalyticsPlanValidator.AllowsMetric(context.Access, id)));
        }

        var dependencies = metric.Values("metric_dependencies")
            .Where(id => AnalyticsPlanValidator.AllowsMetric(context.Access, id) && catalog.Metrics.ContainsKey(id))
            .Select(id => catalog.Metrics[id])
            .ToArray();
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
            dimension = context.Access.AllOrganizations || dimension_id != "enterprise"
                ? (object)dimension : dimension.Project("id", "business_name", "sources", "required_rule_ids"),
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
            if (catalog.FindTable(name) is not { } table
                || (context.Access.Grants.Count != 0
                    && !context.Access.Grants.Any(g => g.SourceKey == table.Text("physical_name"))))
            {
                return Unknown("unknown_table", name, AllowedTableNames(context));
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

    private IEnumerable<string> AllowedTableNames(ToolExecutionContext context) =>
        context.Access.Grants.Count == 0
            ? catalog.Tables.Keys
            : context.Access.Grants.Select(g => g.SourceKey);

    private static ToolExecutionResult Unknown(string code, string? input, IEnumerable<string> available) =>
        new(new { error = new { code, input, available } }, Succeeded: false);
}
