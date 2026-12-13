using System.Globalization;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class SnapshotPeriod
{
    public static (string Period, string Notice) Describe(AnalyticsPlan plan, QueryDataSet data)
    {
        if (plan.StartDate is not { } start || plan.EndDate is not { } end || start == end)
        {
            var date = data.Rows[0].TryGetValue("report_date", out var value) ? $" на {value}" : "";
            return (date, "");
        }

        var requested = $" за период {start} — {end}";
        if (plan.GroupBy is not [("year" or "report_date")]) return (requested, "");

        var key = plan.GroupBy[0];
        var dates = data.Rows.Select(row => row[key].ToString()).ToHashSet(StringComparer.Ordinal);
        var from = DateOnly.ParseExact(start, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var through = DateOnly.ParseExact(end, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var missing = ExpectedSnapshots(from, through, key == "year").Where(date => !dates.Contains(date)).Take(4).ToArray();
        if (missing.Length == 0) return (requested, "");

        var first = dates.Min(StringComparer.Ordinal);
        var last = dates.Max(StringComparer.Ordinal);
        var actual = first == last ? $" за {first}" : $" за {first} — {last}";
        var gaps = string.Join(", ", missing.Take(3)) + (missing.Length > 3 ? " и другие даты" : "");
        return (actual, $"Нет снимков за {gaps}.");
    }

    private static IEnumerable<string> ExpectedSnapshots(DateOnly from, DateOnly through, bool annual)
    {
        for (var year = from.Year; year <= through.Year; year++)
        {
            for (var month = annual ? 12 : 1; month <= 12; month++)
            {
                var date = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
                if (date >= from && date <= through)
                    yield return date.ToString(annual ? "yyyy" : "yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
        }
    }
}
