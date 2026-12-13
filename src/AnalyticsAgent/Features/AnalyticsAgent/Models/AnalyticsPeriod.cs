using System.Globalization;
using System.Text.RegularExpressions;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed partial record AnalyticsPeriod(DateOnly Start, DateOnly End, bool IsYearRange)
{
    public string Instruction =>
        FormattableString.Invariant($"Период уже задан с {Start:yyyy-MM-dd} по {End:yyyy-MM-dd} включительно. Не уточняй период.");

    public static AnalyticsPeriod? Resolve(string question, IReadOnlyList<ConversationTurn> history, DateOnly today)
    {
        // Наследуем период только в цепочке уточнений и до первого явного указания периода.
        for (var index = history.Count - 1; index >= 0 && history[index].NeedsClarification; index--)
        {
            if (Year().IsMatch(question) || RecentMonths().IsMatch(question)) break;
            question = history[index].Question;
        }

        var match = Range().Match(question);
        var yearCount = Year().Count(question);
        var recentMonths = RecentMonths().Match(question);
        if (yearCount == 0) return ResolveRecentMonths(recentMonths, today);
        if (!match.Success || yearCount != 2 || recentMonths.Success) return null;

        var first = int.Parse(match.Groups["first"].Value);
        var last = int.Parse(match.Groups["last"].Value);
        return first <= last ? new(new(first, 1, 1), new(last, 12, 31), IsYearRange: true) : null;
    }

    private static AnalyticsPeriod? ResolveRecentMonths(Match match, DateOnly today)
    {
        if (!match.Success || match.NextMatch().Success) return null;

        var count = match.Groups["count"].Value.ToLowerInvariant();
        var months = count switch
        {
            "" or "один" => 1,
            "два" => 2,
            "три" => 3,
            "четыре" => 4,
            "пять" => 5,
            "шесть" => 6,
            "семь" => 7,
            "восемь" => 8,
            "девять" => 9,
            "десять" => 10,
            "одиннадцать" => 11,
            "двенадцать" => 12,
            _ => int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0
        };
        var currentMonth = new DateOnly(today.Year, today.Month, 1);
        return months > 0 && months <= (today.Year - 1) * 12 + today.Month - 1
            ? new(currentMonth.AddMonths(-months), currentMonth.AddDays(-1), IsYearRange: false)
            : null;
    }

    [GeneratedRegex(@"\b(?:последний\s+месяц|последние\s+(?<count>[0-9]+|[а-яё]+)\s+месяц(?:а|ев)?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RecentMonths();

    [GeneratedRegex(@"(?<!\d)(?:19|20)[0-9]{2}(?!\d)")]
    private static partial Regex Year();

    [GeneratedRegex(@"(?<![\d./-])(?<first>(?:19|20)[0-9]{2})(?:\s*г(?:ода?)?\.?)?\s*(?:[-‑‒–—−]|по|до)\s*(?<last>(?:19|20)[0-9]{2})(?!\d|[./-]\d)", RegexOptions.IgnoreCase)]
    private static partial Regex Range();
}
