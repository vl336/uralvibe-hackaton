using System.Text.Json;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Reports.DTOs.Responses;

namespace HrAssistant.Features.Reports.Services;

internal static class ReportSnapshotMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
            entity.CreatedAt);
    }
}
