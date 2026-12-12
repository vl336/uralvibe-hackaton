using System.Text.Json;
using System.Text.RegularExpressions;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static partial class ReportTitleFormatter
{
    public static string? Format(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String || value.GetString() is not { } text || text.Contains('\0'))
        {
            return null;
        }

        var title = Whitespace().Replace(text, " ").Trim();
        title = Markdown().Replace(title, "$1").Trim();
        while (title.Length >= 2 && (title[0], title[^1]) is
            ('«', '»') or ('“', '”') or ('„', '“') or ('"', '"') or ('\'', '\'') or ('‘', '’'))
        {
            title = title[1..^1].Trim();
        }

        return title.Length == 0 ? null : title;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"^#{1,6} +|\[([^\]]+)\]\([^)]+\)|\*+|`+|~~|__|^_|_$")]
    private static partial Regex Markdown();
}
