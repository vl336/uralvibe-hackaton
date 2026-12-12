using System.Text.Json;
using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using Microsoft.Extensions.Options;
using YamlDotNet.Serialization;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class SemanticCatalog
{
    public IReadOnlyDictionary<string, JsonObject> Tables { get; }
    public IReadOnlyDictionary<string, JsonObject> Relationships { get; }
    public IReadOnlyDictionary<string, JsonObject> Dimensions { get; }
    public IReadOnlyDictionary<string, JsonObject> Metrics { get; }
    private readonly IReadOnlyDictionary<string, JsonObject> rules;
    private readonly IReadOnlyDictionary<string, string> viewSources;

    public SemanticCatalog(IOptions<DatabaseConfig> config)
    {
        var catalog = Load();
        viewSources = catalog.Fields("entities").Select(entry => entry.Value).OfType<JsonObject>()
            .Where(table => table["source_entity"] is not null)
            .ToDictionary(table => table.Text("physical_name"), table => table.Text("source_entity"));

        if (config.Value.ViewsOnly)
        {
            SemanticCatalogFilter.KeepSources(catalog, table =>
                table.Text("entity_type") is "view" || table.Text("entity_type").StartsWith("view_", StringComparison.Ordinal));
        }

        Tables = Index(catalog.Fields("entities"));
        Dimensions = Index(catalog.Fields("dimensions"));
        Metrics = Index(catalog.Fields("metrics"));
        rules = Index(catalog.Fields("rules"));
        Relationships = catalog["relationships"]?.AsArray().OfType<JsonObject>().ToDictionary(r => r.Text("id"))
            ?? throw new InvalidDataException("В семантическом каталоге отсутствует раздел relationships.");

        foreach (var dimension in Dimensions.Values)
        {
            ResolveFilters(dimension["semantic_filters"]);
        }

        foreach (var metric in Metrics.Values)
        {
            ResolveFilters(metric["filters"]);
        }
    }

    public bool IsViewSource(string view, string table) =>
        viewSources.TryGetValue(view, out var source) && source == table;

    public JsonObject? FindTable(string? name)
    {
        var key = name?.Trim();
        return Tables.Values.FirstOrDefault(table =>
            table.Text("id").Equals(key, StringComparison.OrdinalIgnoreCase)
            || table.Text("physical_name").Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    public JsonObject[] RelationshipsBetween(IReadOnlySet<string> tables) =>
        Relationships.Values.Where(link =>
        {
            var from = link.Text("from").Split('.')[0];
            var to = link.Text("to").Split('.')[0];
            return tables.Contains(from) && tables.Contains(to) && (from != to || tables.Count == 1);
        }).ToArray();

    public IEnumerable<JsonObject> RulesFor(string tool, IEnumerable<JsonObject> entries)
    {
        var required = new HashSet<string>(StringComparer.Ordinal) { "sql.read_only" };
        var scope = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            required.UnionWith(entry.Values("required_rule_ids"));
            scope.Add(entry.Text("id"));
            scope.UnionWith(entry.Values("sources"));
            scope.UnionWith(entry.Values("derived_from"));
        }

        foreach (var (id, table) in Tables)
        {
            var name = table.Text("physical_name");
            if (scope.Contains(id) || scope.Contains(name))
            {
                scope.Add(name);
                scope.Add(id);
                scope.UnionWith(table.Fields("columns").Select(column => $"{name}.{column.Key}"));
            }
        }

        return rules.Values.Where(rule => required.Contains(rule.Text("id"))
            || rule.Values("auto_include_in").Contains(tool)
            && (!rule.Values("applies_to").Any() || scope.Overlaps(rule.Values("applies_to"))));
    }

    private static JsonObject Load()
    {
        using var stream = typeof(SemanticCatalog).Assembly.GetManifestResourceStream("semantic_layer.yaml")
            ?? throw new InvalidDataException("В сборке отсутствует semantic_layer.yaml.");
        using var reader = new StreamReader(stream);
        var yaml = new DeserializerBuilder()
            .WithDuplicateKeyChecking()
            .WithAttemptingUnquotedStringTypeDeserialization()
            .Build();
        var data = yaml.Deserialize<object>(reader);
        return JsonSerializer.SerializeToNode(data)?.AsObject()
            ?? throw new InvalidDataException("Семантический каталог пуст.");
    }

    private static Dictionary<string, JsonObject> Index(JsonObject section)
    {
        var result = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var (id, _) in section)
        {
            var entry = section.Fields(id);
            entry["id"] = id;
            result.Add(id, entry);
        }

        return result;
    }

    private void ResolveFilters(JsonNode? filters)
    {
        if (filters is not JsonArray items)
        {
            return;
        }

        foreach (var filter in items.OfType<JsonObject>())
        {
            if (filter["value_ref"]?.GetValue<string>().Split('.') is [var entity, "dictionary", "values", var code]
                && Tables[entity].Fields("dictionary").Fields("values").ContainsKey(code))
            {
                filter["value"] = code;
            }
        }
    }
}
