using System.Text.Json;
using System.Text.Json.Serialization;

namespace HrAssistant.Features.Evaluations.Models;

internal sealed record ReferenceCase(
    string Id,
    [property: JsonPropertyName("cat")] string Category,
    int Difficulty,
    string Intent,
    [property: JsonPropertyName("q")] string Question,
    string? Sql,
    string? Answer,
    string? Note,
    string? Expected,
    string[]? Columns,
    JsonElement[][]? Rows)
{
    public bool RequiresData => Intent is "text" or "table" or "chart";
}
