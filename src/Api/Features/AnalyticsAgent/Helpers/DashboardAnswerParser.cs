using System.Text;
using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.Models;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class DashboardAnswerParser
{
    // У старых ответов таблица могла сохраниться только в Markdown.
    public static IEnumerable<DashboardSource> Parse(ConversationEntry entry, string answer, CachedDataSet[] sets)
    {
        var lines = answer.ReplaceLineEndings("\n").Split('\n');
        var text = new StringBuilder();
        var index = 0;
        var table = 0;
        while (index < lines.Length)
        {
            if (index + 2 >= lines.Length || !lines[index + 2].Contains('|')
                || !IsHeader(lines[index], lines[index + 1], out var columns))
            {
                text.AppendLine(lines[index++]);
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

        var content = text.ToString().Trim();
        if (content.Length > 0)
        {
            yield return new DashboardSource($"{entry.ResultId}:text", entry.ResultId, entry.Question,
                "Вывод агента", "text", Text: content, CanRefresh: false);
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
