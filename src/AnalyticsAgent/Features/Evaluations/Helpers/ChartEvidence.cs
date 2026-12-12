using System.Text.Json;
using System.Text.RegularExpressions;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.Evaluations.Helpers;

internal static partial class ChartEvidence
{
    public static IReadOnlyList<QueryDataSet> Read(AiAgentResult answer)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match block in ChartBlocks().Matches(answer.Answer))
        {
            try
            {
                using var document = JsonDocument.Parse(block.Groups["json"].Value);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object
                    || !root.TryGetProperty("chartSpec", out var spec) || spec.ValueKind != JsonValueKind.Object
                    || !root.TryGetProperty("dataSetId", out var id) || id.ValueKind != JsonValueKind.String
                    || id.GetString() is not { Length: > 0 } value)
                {
                    return [];
                }

                ids.Add(value);
            }
            catch (JsonException)
            {
                return [];
            }
        }

        var sets = answer.DataSets.Where(set => ids.Contains(set.DataSetId) && set.Rows.Count > 0).ToArray();
        return sets.Length == ids.Count ? sets : [];
    }

    [GeneratedRegex(@"(?ms)^[ ]{0,3}(?<fence>`{3,})recharts[ \t]*\r?\n(?<json>.*?)^[ ]{0,3}\k<fence>[ \t]*\r?$")]
    private static partial Regex ChartBlocks();
}
