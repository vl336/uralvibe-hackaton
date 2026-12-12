using System.Text.Json.Nodes;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class SemanticFields
{
    public static Dictionary<string, JsonNode?> Project(this JsonObject entry, params string[] fields) =>
        entry.Where(field => fields.Contains(field.Key)).ToDictionary();

    public static string Text(this JsonObject entry, string key) =>
        entry[key]?.GetValue<string>()
        ?? throw new InvalidDataException($"В семантическом каталоге отсутствует поле {key}.");

    public static IEnumerable<string> Values(this JsonObject entry, string key) =>
        entry[key] is JsonArray values ? values.GetValues<string>() : [];

    public static JsonObject Fields(this JsonObject entry, string key) =>
        entry[key]?.AsObject()
        ?? throw new InvalidDataException($"В семантическом каталоге отсутствует раздел {key}.");
}
