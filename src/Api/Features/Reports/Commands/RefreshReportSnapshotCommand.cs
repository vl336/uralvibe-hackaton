using HrAssistant.Api.Features.Common.Contracts;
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
    IResultChartReader results,
    IAnalyticsQueryRunner queryRunner,
    TimeProvider timeProvider)
    : IRequestHandler<RefreshReportSnapshotCommand, ReportSnapshotDto>
{
    public async Task<ReportSnapshotDto> Handle(RefreshReportSnapshotCommand command, CancellationToken cancellationToken)
    {
        var report = await reports.FindForUpdateAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);

        var evaluation = await accessPolicy.EnsureCanRefreshAsync(report, cancellationToken);

        var template = report.Template
            ?? throw new ReportRefreshFailedException($"У отчёта {report.Id} отсутствует SQL-шаблон.");

        var dataSet = await queryRunner.ExecuteAsync(template.SourceId, template.Sql, cancellationToken);
        var (charts, statements) = await RefreshChartsAsync(report, template, dataSet, cancellationToken);
        var now = timeProvider.GetUtcNow();

        var snapshot = await reports.AppendSnapshotSafeAsync(
            report.Id,
            nextSnapshotNo => ReportSnapshotMapper.Create(report.Id, nextSnapshotNo, dataSet, charts, statements, now),
            now,
            cancellationToken);

        return ReportSnapshotMapper.ToDto(snapshot, evaluation.Capabilities.CanViewSql);
    }

    private async Task<(IReadOnlyList<ChartResponse> Charts, IEnumerable<string> Statements)> RefreshChartsAsync(
        Report report, ReportTemplate template, QueryDataSet primary, CancellationToken cancellationToken)
    {
        if (template.ChartSpec is null)
        {
            return ([], []);
        }

        IReadOnlyList<SavedChart> plans = report.ResultId is { } resultId
            ? await results.ListAsync(resultId, cancellationToken)
            : [];
        var previousIds = ReportSnapshotMapper.ReadChartIds(report.Snapshots.MaxBy(snapshot => snapshot.SnapshotNo));
        if (plans.Count == 0)
        {
            var spec = ReadValidatedSpec(template.ChartSpec, primary);
            return (previousIds switch
            {
                [] => [],
                [var id] => [new ChartResponse(id, spec, ChartData.From(primary))],
                _ => throw new ReportDataUnavailableException()
            }, [primary.Sql]);
        }

        if (previousIds.Count > 0 && !previousIds.SequenceEqual(plans.Select(plan => plan.Id)))
        {
            throw new ReportDataUnavailableException();
        }

        // Запрос возвращает новый DataSetId, а связи графиков заданы идентификаторами исходного результата.
        var dataSets = new Dictionary<(string Source, string Id), QueryDataSet>
        {
            [(template.SourceId, template.DataSetId)] = primary
        };
        var charts = new List<ChartResponse>(plans.Count);
        foreach (var plan in plans)
        {
            var key = (plan.SourceId, plan.DataSetId);
            if (!dataSets.TryGetValue(key, out var dataSet))
            {
                dataSet = await queryRunner.ExecuteAsync(plan.SourceId, plan.Sql, cancellationToken);
                dataSets.Add(key, dataSet);
            }

            var spec = ReadValidatedSpec(plan.ChartSpecJson, dataSet);
            charts.Add(new ChartResponse(plan.Id, spec, ChartData.From(dataSet)));
        }

        return (charts, dataSets.Values.Select(data => data.Sql));
    }

    private static ChartSpec ReadValidatedSpec(string json, QueryDataSet dataSet)
    {
        var spec = ChartSpecReader.Read(json);
        if (!ChartValidator.IsValid(spec, dataSet, allowEmpty: true))
        {
            throw new AgentException("Обновлённые данные не соответствуют полям или типу сохранённого графика.", 409);
        }

        return spec;
    }
}
