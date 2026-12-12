using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Validation;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static partial class ChartAnswerFormatter
{
    private const string ChartUnavailable = "График недоступен.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true
    };

    internal static FormattedAnswer Format(string answer, IReadOnlyList<QueryDataSet> dataSets)
    {
        var charts = new List<BoundChart>();
        var formatted = RechartsBlocks().Replace(answer, match =>
        {
            var chart = Bind(match.Groups["json"].Value, dataSets);
            if (chart is null)
            {
                return ChartUnavailable;
            }

            charts.Add(chart);
            return FormatLegacyBlock(chart.ChartSpec, chart.DataSet);
        });
        return new FormattedAnswer(formatted, charts);
    }

    private static BoundChart? Bind(string json, IReadOnlyList<QueryDataSet> dataSets)
    {
        ChartBlock? block;
        try
        {
            block = JsonSerializer.Deserialize<ChartBlock>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }

        if (block is null || string.IsNullOrWhiteSpace(block.DataSetId))
        {
            return null;
        }

        var dataSet = dataSets.FirstOrDefault(set => set.DataSetId == block.DataSetId);
        return dataSet is not null && ChartValidator.IsValid(block.ChartSpec, dataSet)
            ? new BoundChart(block.ChartSpec, dataSet)
            : null;
    }

    private static string FormatLegacyBlock(ChartSpec spec, QueryDataSet dataSet)
    {
        var unit = spec.Series[0].Unit;
        var chart = new
        {
            spec.Type,
            spec.Orientation,
            spec.Title,
            spec.Subtitle,
            spec.CategoryKey,
            spec.Series,
            unit = spec.Series.All(series => series.Unit == unit) ? unit : null,
            data = dataSet.Rows,
            truncated = dataSet.Truncated ? true : (bool?)null
        };
        return $"```recharts\n{JsonSerializer.Serialize(chart, JsonOptions)}\n```";
    }

    [GeneratedRegex("""(?m)^[ ]{0,3}(?<fence>`{3,})[ \t]*recharts[ \t]*\r?\n(?<json>(?:(?![ ]{0,3}`{3,})[^\n]*\n)*)^[ ]{0,3}\k<fence>[ \t]*(?=\r?$)""")]
    private static partial Regex RechartsBlocks();
}
