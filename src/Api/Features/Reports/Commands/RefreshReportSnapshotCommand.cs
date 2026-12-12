using System.Text.Json;
using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Validation;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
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
        if (template.ChartSpec is { } chartSpec && !ChartValidator.IsValid(ChartSpecReader.Read(chartSpec), dataSet, allowEmpty: true))
        {
            throw new AgentException("Обновлённые данные не соответствуют полям или типу сохранённого графика.", 409);
        }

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
