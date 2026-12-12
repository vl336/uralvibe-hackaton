using System.Text;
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
        var blocks = RechartsBlocks().Matches(answer);
        if (blocks.Count == 0)
        {
            return new FormattedAnswer(answer, answer, [], null);
        }

        var charts = new List<BoundChart>();
        string? reportTitle = null;
        var formatted = new StringBuilder();
        var history = new StringBuilder();
        var offset = 0;
        foreach (Match match in blocks)
        {
            formatted.Append(answer, offset, match.Index - offset);
            history.Append(answer, offset, match.Index - offset);
            offset = match.Index + match.Length;
            var block = ReadBlock(match.Groups["json"].Value);
            if (block is null || string.IsNullOrWhiteSpace(block.DataSetId)
                || dataSets.FirstOrDefault(set => set.DataSetId == block.DataSetId) is not { } dataSet
                || !ChartValidator.IsValid(block.ChartSpec, dataSet))
            {
                formatted.Append(ChartUnavailable);
                history.Append(ChartUnavailable);
                continue;
            }

            reportTitle ??= ReportTitleFormatter.Format(block.SuggestedReportTitle);
            charts.Add(new BoundChart(block.ChartSpec, dataSet));
            formatted.Append(FormatLegacyBlock(block.ChartSpec, dataSet));
            history.Append("График «").Append(block.ChartSpec.Title).Append("».");
        }

        formatted.Append(answer.AsSpan(offset));
        history.Append(answer.AsSpan(offset));
        return new FormattedAnswer(formatted.ToString(), history.ToString(), charts, reportTitle);
    }

    private static ChartBlock? ReadBlock(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ChartBlock>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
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
