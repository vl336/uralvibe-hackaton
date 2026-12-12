using System.Text.Json.Nodes;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class SemanticCatalogFilter
{
    public static void KeepSources(JsonObject catalog, Func<JsonObject, bool> include)
    {
        var tables = catalog.Fields("entities");
        Keep(tables, include);
        var names = tables.Select(t => t.Key).ToHashSet(StringComparer.Ordinal);
        names.UnionWith(tables.Select(t => tables.Fields(t.Key).Text("physical_name")));
        bool IsVisible(string source) => names.Contains(source.Split('.')[0]);
        RemoveHiddenOrigins(tables, names);
        var linkIds = FilterRelationships(catalog, IsVisible);

        var dimensions = catalog.Fields("dimensions");
        Keep(dimensions, dimension => dimension.Values("sources").All(IsVisible)
            && dimension.Values("derived_from").All(IsVisible)
            && (dimension["dictionary_entity"] is null || IsVisible(dimension.Text("dictionary_entity"))));

        var metrics = catalog.Fields("metrics");
        Keep(metrics, metric => metric.Values("source_entities").All(IsVisible)
            && metric.Values("relationship_refs").All(linkIds.Contains)
            && metric.Values("dimensions").All(dimensions.ContainsKey));
        Keep(metrics, metric => metric.Values("metric_dependencies").All(metrics.ContainsKey));

        FilterRuleTargets(catalog.Fields("rules"), target =>
            IsVisible(target) || dimensions.ContainsKey(target) || metrics.ContainsKey(target));
    }

    private static void RemoveHiddenOrigins(JsonObject tables, HashSet<string> names)
    {
        foreach (var (_, entry) in tables)
        {
            if (entry?["source_entity"] is { } source && !names.Contains(source.GetValue<string>()))
            {
                entry.AsObject().Remove("source_entity");
            }
        }
    }

    private static HashSet<string> FilterRelationships(JsonObject catalog, Func<string, bool> isVisible)
    {
        var links = catalog["relationships"]?.AsArray()
            ?? throw new InvalidDataException("В семантическом каталоге отсутствует раздел relationships.");
        foreach (var link in links.OfType<JsonObject>().ToArray())
        {
            if (!isVisible(link.Text("from")) || !isVisible(link.Text("to")))
            {
                links.Remove(link);
            }
        }

        return links.OfType<JsonObject>().Select(link => link.Text("id")).ToHashSet();
    }

    private static void FilterRuleTargets(JsonObject rules, Func<string, bool> isVisible)
    {
        foreach (var (_, rule) in rules)
        {
            if (rule?["applies_to"] is not JsonArray { Count: > 0 } targets)
            {
                continue;
            }

            var visible = targets.GetValues<string>().Where(isVisible).ToArray();
            rule["applies_to"] = new JsonArray(visible.Select(value => JsonValue.Create(value)).ToArray());
            if (visible.Length == 0)
            {
                rule["auto_include_in"] = new JsonArray();
            }
        }
    }

    private static void Keep(JsonObject entries, Func<JsonObject, bool> include)
    {
        foreach (var (id, _) in entries.ToArray())
        {
            if (!include(entries.Fields(id)))
            {
                entries.Remove(id);
            }
        }
    }
}
