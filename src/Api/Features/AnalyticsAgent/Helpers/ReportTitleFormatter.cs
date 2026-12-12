using System.Text.Json;
using System.Text.RegularExpressions;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static partial class ReportTitleFormatter
{
    private const string Date = @"\d{4}-\d{2}-\d{2}|\d{1,2}\.\d{1,2}\.\d{4}";
    private const string Year = @"(?:19|20)\d{2}(?:\s*(?:год[ауы]?|годов|гг?))?";
    private const string Month = @"(?:\d{1,2} )?(?:(?:январ|феврал|апрел|июн|июл|сентябр|октябр|ноябр|декабр)[ьяе]" +
        @"|(?:март|август)[ае]?|ма[йяе])";
    private const string Quarter = @"(?:[1-4]|iv|i{1,3})(?:-й|-м|-е)? ?(?:квартал[ае]?|кв|полугоди[еи])|q[1-4]";
    private const string Relative = @"сегодня|вчера|(?:с начала|на начало|на конец|к концу) (?:года|квартала|месяца)|" +
        @"(?:за \d+ |(?:прошл\w*|последн\w*|текущ\w*|этот|этом|эту) (?:\d+ )?)" +
        @"(?:год[ауы]?|лет|месяц\w*|квартал\w*|недел\w*|день|дня|дней)";
    private const string Period = @"\b(?:" + Date + "|" + Year + "|" + Month + "|" + Quarter + "|" + Relative + @")\b\.?";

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

        return WithoutPeriod(title);
    }

    public static string? FromQuestion(string question)
    {
        const int maxLength = 120;
        var title = WithoutPeriod(Whitespace().Replace(question, " ").Trim());
        return title is { Length: > maxLength } ? title[..(maxLength - 1)].TrimEnd() + "…" : title;
    }

    private static string? WithoutPeriod(string title)
    {
        var topic = PeriodRange().Replace(title, " ");
        if (topic == title)
        {
            return title.Length == 0 ? null : title;
        }

        topic = Whitespace().Replace(EmptyParentheses().Replace(topic, " "), " ")
            .Trim(' ', ',', '.', ':', ';', '?', '!', '—', '–', '-');
        return topic.Length == 0 ? null : topic;
    }

    [GeneratedRegex(@"\b(?:за период )?(?:по состоянию на |на |за |в |с |по |до |от |к )?" +
        @"(?:начал[оаеу] |конец |конц[аеу] |итогам )?" +
        Period + @"(?: ?(?:[–—,-]|по|до|и)? ?" + Period + ")*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PeriodRange();

    [GeneratedRegex(@"\(\s*\)")]
    private static partial Regex EmptyParentheses();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"^#{1,6} +|\[([^\]]+)\]\([^)]+\)|\*+|`+|~~|__|^_|_$")]
    private static partial Regex Markdown();
}
