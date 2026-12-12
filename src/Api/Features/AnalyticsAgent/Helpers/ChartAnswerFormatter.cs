using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static partial class ChartAnswerFormatter
{
    private const string ChartUnavailable = "График недоступен.";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly JsonDocumentOptions DocumentOptions = new() { AllowDuplicateProperties = false };

    internal static string EmbedData(string answer, IReadOnlyList<QueryDataSet> dataSets) =>
        RechartsBlocks().Replace(answer, match => FormatChart(match.Groups["json"].Value, dataSets));

    private static string FormatChart(string json, IReadOnlyList<QueryDataSet> dataSets)
    {
        JsonObject? chart;
        try
        {
            chart = JsonNode.Parse(json, documentOptions: DocumentOptions) as JsonObject;
        }
        catch (JsonException)
        {
            return ChartUnavailable;
        }

        if (chart is null
            || chart["dataSetIndex"] is not JsonValue index
            || !index.TryGetValue<int>(out var dataSetIndex)
            || dataSetIndex < 0
            || dataSetIndex >= dataSets.Count)
        {
            return ChartUnavailable;
        }

        var dataSet = dataSets[dataSetIndex];
        if (dataSet.Rows.Count == 0)
        {
            return ChartUnavailable;
        }

        chart.Remove("dataSetIndex");
        chart["data"] = JsonSerializer.SerializeToNode(dataSet.Rows);
        chart.Remove("truncated");
        if (dataSet.Truncated)
        {
            chart["truncated"] = true;
        }

        return $"```recharts\n{chart.ToJsonString(JsonOptions)}\n```";
    }

    [GeneratedRegex("""(?m)^[ ]{0,3}(?<fence>`{3,})[ \t]*recharts[ \t]*\r?\n(?<json>[\s\S]*?)^[ ]{0,3}\k<fence>[ \t]*(?=\r?$)""")]
    private static partial Regex RechartsBlocks();
}
