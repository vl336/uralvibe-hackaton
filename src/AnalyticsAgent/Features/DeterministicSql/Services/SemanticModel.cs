using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.DeterministicSql.Models;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.DeterministicSql.Services;

internal sealed class SemanticModel(SemanticCatalog catalog)
{
    public static SemanticModel Create() => new(new SemanticCatalog(Options.Create(new DatabaseConfig { ViewsOnly = false })));

    public MetricDefinition Metric(string id)
    {
        if (!catalog.Metrics.TryGetValue(id, out var metric) || metric["compiler"] is not JsonObject recipe)
        {
            throw new AnalyticalQueryException("unsupported_metric", $"Прототип не поддерживает метрику «{id}».");
        }

        var strategy = recipe.Text("strategy") switch
        {
            "snapshot_or_assignment" => MetricStrategy.SnapshotOrAssignment,
            "average_snapshots" => MetricStrategy.AverageSnapshots,
            "count_events" => MetricStrategy.CountEvents,
            "ratio" => MetricStrategy.Ratio,
            _ => throw new InvalidDataException("Неизвестная стратегия расчёта метрики.")
        };
        var filters = strategy == MetricStrategy.CountEvents && metric["filters"] is JsonArray values
            ? values.Select(ReadFilter).ToArray()
            : [];
        var eventEntity = recipe["event_entity"]?.GetValue<string>();
        var eventType = filters.SingleOrDefault(filter => filter.Column == new ColumnRef(eventEntity!, "mv_type"))?.Value as string;
        var eventOrganization = eventType is not null
            ? Column($"{eventEntity}.{Rule(metric, "event.org_side").Fields("event_org_column").Text(eventType)}")
            : null;
        if (strategy == MetricStrategy.CountEvents && eventOrganization is null)
            throw new InvalidDataException("Для событий должен быть указан обязательный тип с определённой стороной оргсвязи.");
        var ratio = strategy == MetricStrategy.Ratio ? Rule(metric, recipe.Text("ratio_rule")) : null;
        return new MetricDefinition(id, strategy, metric.Values("dimensions").ToHashSet(StringComparer.Ordinal),
            metric.Values("metric_dependencies").ToArray(),
            recipe["snapshot_value"] is JsonValue value ? Column(value.GetValue<string>()) : null,
            recipe["assignment_entity"]?.GetValue<string>(), eventEntity, filters, eventOrganization,
            ratio is null ? null : new RatioDefinition(ratio.Text("numerator"), ratio.Text("denominator"),
                ratio["scale"]!.GetValue<double>()));
    }

    public DimensionDefinition Dimension(string id)
    {
        var isOrganization = id is "organization_unit" or "division" or "enterprise" or "shop";
        if ((!isOrganization && id != "personnel_category") || !catalog.Dimensions.TryGetValue(id, out var dimension))
        {
            throw new AnalyticalQueryException("unsupported_dimension", $"Прототип не поддерживает измерение «{id}».");
        }

        var source = dimension.Values("sources").Take(2).Select(Column).ToArray();
        var label = source[1];
        var key = isOrganization ? source[0] : Column($"{label.Entity}.{catalog.Tables[label.Entity].Values("primary_key").Single()}");
        return new DimensionDefinition(id, key, label, isOrganization);
    }

    public string EnterpriseName(string value)
    {
        var aliases = catalog.Dimensions["enterprise"].Fields("aliases");
        var matches = aliases.Where(entry => entry.Key.Equals(value, StringComparison.OrdinalIgnoreCase)
            || entry.Value is JsonArray names && names.GetValues<string>().Contains(value, StringComparer.OrdinalIgnoreCase))
            .Select(entry => entry.Key).ToArray();
        return matches.Length switch
        {
            0 => value,
            1 => matches[0],
            _ => throw new AnalyticalQueryException("clarify_organization", "Уточните предприятие: алиас неоднозначен.")
        };
    }

    public string PhysicalName(string entity) => catalog.Tables[entity].Text("physical_name");

    public ColumnRef TemporalColumn(string entity, string role) =>
        Column($"{entity}.{catalog.Tables[entity].Fields("temporal_columns").Text(role)}");

    public JoinDefinition[] Path(string root, string target, ColumnRef? organizationSide)
    {
        if (root == target)
        {
            return [];
        }

        var headcount = catalog.Metrics["headcount"];
        var categoryRule = Rule(headcount, "category.source");
        var categorySource = target == "d_cat" ? root switch
        {
            "f_hc_month" => Column(categoryRule.Text("snapshot_category")),
            "f_assign" => Column(categoryRule.Text("assignment_category")),
            _ => null
        } : null;
        var edges = catalog.Relationships.Values
            .Where(item => item.Text("cardinality") is "many_to_one" or "one_to_one")
            .Select(item => new JoinDefinition(item.Text("id"), Column(item.Text("from")), Column(item.Text("to"))))
            .Where(edge => !catalog.Tables[edge.To.Entity].Text("entity_type").StartsWith("fact_", StringComparison.Ordinal)
                && catalog.Tables[edge.To.Entity].Values("primary_key").SequenceEqual([edge.To.Name])
                && edge.From.Entity != edge.To.Entity
                && (edge.To.Entity != "d_cat" || categorySource is null || edge.From == categorySource)
                && (edge.To.Entity != "v_org_path" || organizationSide is null || edge.From == organizationSide))
            .ToArray();
        var firstHops = edges.Where(edge => edge.From.Entity == root).ToArray();
        var direct = firstHops.Where(edge => edge.To.Entity == target).Select(edge => new[] { edge }).ToArray();
        var paths = direct.Length > 0 ? direct : firstHops.SelectMany(first => edges
            .Where(second => second.From.Entity == first.To.Entity && second.To.Entity == target)
            .Select(second => new[] { first, second })).ToArray();
        return paths.Length switch
        {
            1 => paths[0],
            0 => throw new AnalyticalQueryException("unsupported_join", $"Нет безопасной связи {root} → {target}."),
            _ => throw new AnalyticalQueryException("ambiguous_join", $"Неоднозначная связь {root} → {target}.")
        };
    }

    private ColumnRef Column(string reference)
    {
        if (reference.Split('.') is [var entity, var name]
            && catalog.Tables.TryGetValue(entity, out var table) && table.Fields("columns").ContainsKey(name))
        {
            return new ColumnRef(entity, name);
        }

        throw new InvalidDataException($"Неизвестный столбец семантического каталога: {reference}.");
    }

    private JsonObject Rule(JsonObject metric, string id) => catalog.RulesFor("compiler", [metric])
        .Single(rule => rule.Text("id") == id).Fields("sql_constraint");

    private MetricFilter ReadFilter(JsonNode? node)
    {
        var filter = node?.AsObject() ?? throw new InvalidDataException("Не задан обязательный фильтр метрики.");
        if (filter.Text("operator") != "=" || filter["value"] is not JsonValue literal)
        {
            throw new InvalidDataException("Компилятор поддерживает обязательные фильтры только с оператором равенства.");
        }

        object value = literal.TryGetValue<int>(out var number) ? number : literal.GetValue<string>();
        return new MetricFilter(Column(filter.Text("column")), value);
    }
}
