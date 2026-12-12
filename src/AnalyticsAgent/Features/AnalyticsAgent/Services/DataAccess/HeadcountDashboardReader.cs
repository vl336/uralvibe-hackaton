using System.Globalization;
using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class HeadcountDashboardReader(
    IAnalyticsAccessProvider accessProvider,
    SqlQueryExecutor executor) : IHeadcountDashboard
{
    public async Task<HeadcountDashboard> GetAsync(CancellationToken cancellationToken)
    {
        var access = await accessProvider.GetAsync(cancellationToken);
        var structure = await ReadAsync(
            new AnalyticsPlan("headcount", ["division"], [], null, null, null), access, cancellationToken);
        var reportDate = ReadDate(structure[0]);
        var divisions = structure
            .Select(row => new HeadcountDivision(row["division"].GetString() ?? "Без дивизиона", row["headcount"].GetInt64()))
            .OrderByDescending(division => division.Count)
            .ToArray();

        var start = new DateOnly(reportDate.Year, reportDate.Month, 1).AddMonths(-5);
        var trend = await ReadAsync(
            new AnalyticsPlan("headcount", ["report_date"], [], ToIso(start), ToIso(reportDate), null),
            access, cancellationToken);
        var months = trend.Select(row => new HeadcountMonth(ReadDate(row), row["headcount"].GetInt64()))
            .OrderBy(month => month.Date)
            .ToArray();

        return new HeadcountDashboard(reportDate, divisions, months);
    }

    private async Task<IReadOnlyList<IReadOnlyDictionary<string, JsonElement>>> ReadAsync(
        AnalyticsPlan plan, AnalyticsAccess access, CancellationToken cancellationToken)
    {
        var result = await executor.ExecuteAsync(plan, access, cancellationToken);
        return result.DataSet is { Truncated: false, Rows.Count: > 0 } data
            ? data.Rows
            : throw new AgentException("Не удалось получить полный сводный отчёт по численности.");
    }

    private static DateOnly ReadDate(IReadOnlyDictionary<string, JsonElement> row) =>
        DateOnly.TryParseExact(row["report_date"].GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)
            ? date
            : throw new AgentException("Не удалось определить дату снимка численности.");

    private static string ToIso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
