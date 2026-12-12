using System.Text.Json;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record RefreshReportSnapshotCommand(string ReportId) : IRequest<ReportSnapshotDto>;

internal sealed class RefreshReportSnapshotHandler(
    ReportRepository reports,
    IReportAccessPolicy accessPolicy,
    IAnalyticsQueryRunner queryRunner,
    TimeProvider timeProvider)
    : IRequestHandler<RefreshReportSnapshotCommand, ReportSnapshotDto>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ReportSnapshotDto> Handle(RefreshReportSnapshotCommand command, CancellationToken cancellationToken)
    {
        var report = await reports.FindForUpdateAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);

        var evaluation = await accessPolicy.EnsureCanRefreshAsync(report, cancellationToken);

        var template = report.Template
            ?? throw new ReportRefreshFailedException($"У отчёта {report.Id} отсутствует SQL-шаблон.");

        var dataSet = await queryRunner.ExecuteAsync(template.SourceId, template.Sql, cancellationToken);
        var now = timeProvider.GetUtcNow();

        var snapshot = await reports.AppendSnapshotSafeAsync(
            report.Id,
            nextSnapshotNo => new ReportSnapshot
            {
                Id = $"snp_{Guid.NewGuid():N}",
                ReportId = report.Id,
                SnapshotNo = nextSnapshotNo,
                ColumnsJson = JsonSerializer.Serialize(dataSet.Columns, JsonOptions),
                RowsJson = JsonSerializer.Serialize(dataSet.Rows, JsonOptions),
                Truncated = dataSet.Truncated,
                Sql = string.IsNullOrWhiteSpace(dataSet.Sql) ? template.Sql : dataSet.Sql,
                CreatedAt = now
            },
            now,
            cancellationToken);

        return ReportSnapshotMapper.ToDto(snapshot, evaluation.Capabilities.CanViewSql);
    }
}
