using System.Text.Json;
using System.Text.RegularExpressions;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.Evaluations.Helpers;

internal static partial class ChartEvidence
{
    public static (IReadOnlyList<QueryDataSet> Sets, string? Error) Read(AiAgentResult answer)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var blocks = ChartBlocks().Matches(answer.Answer);
        if (blocks.Count == 0)
        {
            return ([], "Ожидался график. В ответе нет Markdown-блока recharts.");
        }

        foreach (Match block in blocks)
        {
            try
            {
                using var document = JsonDocument.Parse(block.Groups["json"].Value);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object
                    || !root.TryGetProperty("chartSpec", out var spec) || spec.ValueKind != JsonValueKind.Object)
                {
                    return ([], "В блоке recharts отсутствует объект chartSpec.");
                }

                if (!root.TryGetProperty("dataSetId", out var id) || id.ValueKind != JsonValueKind.String
                    || id.GetString() is not { Length: > 0 } value)
                {
                    return ([], "В блоке recharts не указан строковый dataSetId.");
                }

                ids.Add(value);
            }
            catch (JsonException)
            {
                return ([], "Блок recharts содержит некорректный JSON.");
            }
        }

        var sets = answer.DataSets.Where(set => ids.Contains(set.DataSetId) && set.Rows.Count > 0).ToArray();
        ids.ExceptWith(sets.Select(set => set.DataSetId));
        return ids.Count == 0
            ? (sets, null)
            : ([], $"График ссылается на пустой или неизвестный набор данных «{string.Join(", ", ids)}».");
    }

    [GeneratedRegex(@"(?ms)^[ ]{0,3}(?<fence>`{3,})recharts[ \t]*\r?\n(?<json>.*?)^[ ]{0,3}\k<fence>[ \t]*\r?$")]
    private static partial Regex ChartBlocks();
}
