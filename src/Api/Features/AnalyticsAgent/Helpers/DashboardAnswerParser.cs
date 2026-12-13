using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.Models;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class DashboardAnswerParser
{
    // У старых ответов таблица могла сохраниться только в Markdown.
    public static IEnumerable<DashboardSource> ParseTables(ConversationEntry entry, CachedDataSet[] sets)
    {
        var lines = entry.Answer.ReplaceLineEndings("\n").Split('\n');
        var index = 0;
        var table = 0;
        while (index + 2 < lines.Length)
        {
            if (!lines[index + 2].Contains('|') || !IsHeader(lines[index], lines[index + 1], out var columns))
            {
                index++;
                continue;
            }

            index += 2;
            var rows = new List<IReadOnlyDictionary<string, JsonElement>>();
            while (index < lines.Length && lines[index].Contains('|'))
            {
                var cells = Cells(lines[index++]);
                var row = new Dictionary<string, JsonElement>();
                for (var i = 0; i < columns.Length; i++)
                {
                    row[columns[i]] = JsonSerializer.SerializeToElement(cells.ElementAtOrDefault(i) ?? "");
                }

                rows.Add(row);
            }

            if (sets.Any(set => set.Columns.SequenceEqual(columns))) continue;

            table++;
            yield return new DashboardSource($"{entry.ResultId}:markdown:{table}", entry.ResultId, entry.Question,
                $"Таблица из ответа {table}", "table", Columns: columns, Rows: rows, Truncated: false, CanRefresh: false);
        }
    }

    private static bool IsHeader(string header, string separator, out string[] columns)
    {
        columns = [];
        if (!header.Contains('|') || !separator.Contains('|')) return false;

        columns = Cells(header);
        var dividers = Cells(separator);
        return columns.Length == dividers.Length && columns.Distinct().Count() == columns.Length
            && columns.All(column => column.Length > 0)
            && dividers.All(cell => cell.Trim(':') is { Length: > 0 } line && line.All(c => c == '-'));
    }

    private static string[] Cells(string line)
    {
        var cells = line.Trim().Replace("\\|", "\0", StringComparison.Ordinal);
        if (cells.StartsWith('|')) cells = cells[1..];
        if (cells.EndsWith('|')) cells = cells[..^1];
        return cells.Split('|', StringSplitOptions.TrimEntries).Select(cell => cell.Replace('\0', '|')).ToArray();
    }
}
