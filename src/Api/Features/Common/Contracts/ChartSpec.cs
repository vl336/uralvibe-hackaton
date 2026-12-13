using System.Text.Json.Serialization;

namespace HrAssistant.Api.Features.Common.Contracts;

public sealed record ChartSpec(
    int Version,
    ChartType Type,
    string Title,
    string CategoryKey,
    IReadOnlyList<ChartSeries> Series,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ChartOrientation? Orientation = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Subtitle = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? PartsOfWhole = null);

public sealed record ChartSeries(
    string DataKey,
    string Label,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Unit = null);
