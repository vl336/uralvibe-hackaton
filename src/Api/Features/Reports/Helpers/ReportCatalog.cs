using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Models;

namespace HrAssistant.Features.Reports.Helpers;

internal static class ReportCatalog
{
    public static ReportSummaryResponse Summarize(
        ReportCatalogEntry item, string scope, string author, ReportCapabilitiesDto capabilities)
    {
        var report = item.Report;
        return new ReportSummaryResponse(
            report.Id, scope, report.Title, author,
            DateOnly.FromDateTime(report.UpdatedAt.UtcDateTime), report.UpdatedAt,
            item.HasChart ? "chart" : "table",
            item.HasChart ? "График" : "Таблица",
            item.LatestRowCount ?? 0,
            item.IsFavorite,
            ReportLinks.Workspace(report.Id),
            capabilities with { CanRefresh = capabilities.CanRefresh && item.LatestRowCount.HasValue });
    }

    public static ReportListResponse Page(
        IReadOnlyList<ReportSummaryResponse> visible, ListReportsRequest filters, DateOnly today)
    {
        var authors = visible.Select(item => item.Author).Distinct().Order(StringComparer.OrdinalIgnoreCase).ToArray();
        var query = Normalize(filters.Query ?? "");
        var from = int.TryParse(filters.Period, out var days) ? today.AddDays(1 - days) : DateOnly.MinValue;
        var matching = visible.Where(item =>
            (filters.Favorites == "all" || item.IsFavorite)
            && (filters.Type == "all" || filters.Type == item.Type)
            && (string.IsNullOrWhiteSpace(filters.Author) || item.Author == filters.Author)
            && (filters.Period == "all" || item.Updated >= from && item.Updated <= today)
            && (query.Length == 0 || Normalize(item.Title).Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var page = Sort(matching, filters.Sort).ThenBy(item => item.Id, StringComparer.Ordinal)
            .Skip(filters.Offset).Take(filters.Limit).ToArray();
        return new ReportListResponse(page, matching.Count, filters.Offset, filters.Limit, authors);
    }

    private static IOrderedEnumerable<ReportSummaryResponse> Sort(
        IEnumerable<ReportSummaryResponse> reports, string sort) =>
        sort switch
        {
            "oldest" => reports.OrderBy(item => item.UpdatedAt),
            "title" => reports.OrderBy(item => Normalize(item.Title), StringComparer.OrdinalIgnoreCase),
            "favorites" => reports.OrderByDescending(item => item.IsFavorite).ThenByDescending(item => item.UpdatedAt),
            _ => reports.OrderByDescending(item => item.UpdatedAt)
        };

    private static string Normalize(string value) => value.Trim().Replace('ё', 'е').Replace('Ё', 'Е');
}
