using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;

namespace HrAssistant.Features.Reports.Services;

internal static class ReportSnapshotMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string JoinSql(IEnumerable<string> statements) =>
        string.Join(";\n\n", statements.Select(sql => sql.TrimEnd().TrimEnd(';')).Distinct(StringComparer.Ordinal));

    public static ReportSnapshot Create(
        string reportId, int snapshotNo, QueryDataSet dataSet, IReadOnlyList<ChartResponse> charts,
        IEnumerable<string> statements, DateTimeOffset now) =>
        new()
        {
            Id = $"snp_{Guid.NewGuid():N}",
            ReportId = reportId,
            SnapshotNo = snapshotNo,
            ColumnsJson = JsonSerializer.Serialize(dataSet.Columns, JsonOptions),
            RowsJson = JsonSerializer.Serialize(dataSet.Rows, JsonOptions),
            ChartsJson = charts.Count > 0 ? JsonSerializer.Serialize(charts, JsonOptions) : null,
            Truncated = dataSet.Truncated,
            Sql = charts.Count > 1 ? JoinSql(statements) : dataSet.Sql,
            CreatedAt = now
        };

    public static IReadOnlyList<string> ReadChartIds(ReportSnapshot? snapshot)
    {
        if (snapshot?.ChartsJson is not { } json)
        {
            return [];
        }

        // Для проверки состава сетки не нужно материализовывать все строки каждого графика.
        using var charts = JsonDocument.Parse(json);
        return charts.RootElement.EnumerateArray()
            .Select(chart => chart.GetProperty("id").GetString() ?? throw new ReportDataUnavailableException())
            .ToArray();
    }

    public static ReportSnapshotDto ToDto(ReportSnapshot entity, bool canViewSql)
    {
        var columns = JsonSerializer.Deserialize<IReadOnlyList<string>>(entity.ColumnsJson, JsonOptions) ?? [];
        var rows = JsonSerializer.Deserialize<IReadOnlyList<IReadOnlyDictionary<string, JsonElement>>>(entity.RowsJson, JsonOptions) ?? [];

        return new ReportSnapshotDto(
            entity.Id,
            entity.SnapshotNo,
            columns,
            rows,
            entity.Truncated,
            canViewSql ? entity.Sql : null,
            entity.CreatedAt,
            entity.ChartsJson is { } json ? JsonSerializer.Deserialize<ChartResponse[]>(json, JsonOptions) : null);
    }
}
