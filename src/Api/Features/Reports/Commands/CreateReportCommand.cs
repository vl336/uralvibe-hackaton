using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Queries;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record CreateReportCommand(string? Title, string? ResultId = null) : IRequest<ReportResponse?>;

internal sealed class CreateReportHandler(
    ReportRepository reports,
    IResultChartReader results,
    IReportAccessPolicy accessPolicy,
    TimeProvider timeProvider)
    : IRequestHandler<CreateReportCommand, ReportResponse?>
{
    public async Task<ReportResponse?> Handle(CreateReportCommand request, CancellationToken cancellationToken)
    {
        if (request.ResultId is not { } resultId)
        {
            var created = await reports.CreateAsync(Title(request.Title, null), cancellationToken);
            var access = await accessPolicy.EnsureCanReadAsync(created, cancellationToken);
            return GetReportHandler.MapReport(created, access.Capabilities);
        }

        var source = await results.FindResultAsync(resultId, cancellationToken);
        if (source is null)
        {
            return null;
        }

        var report = await reports.FindByResultAsync(resultId, cancellationToken)
            ?? throw new ReportDataUnavailableException();
        var evaluation = await accessPolicy.EnsureCanEditAsync(report, cancellationToken);
        if (report.Template is null || report.Snapshots.Count == 0)
        {
            throw new ReportDataUnavailableException();
        }

        if (report.Status == "draft")
        {
            report.Title = Title(request.Title, source.SuggestedReportTitle);
            await reports.SaveAsync(report, timeProvider.GetUtcNow(), cancellationToken);
        }

        return GetReportHandler.MapReport(report, evaluation.Capabilities);
    }

    private static string Title(string? requested, string? suggested) =>
        !string.IsNullOrWhiteSpace(requested) ? requested.Trim()
        : !string.IsNullOrWhiteSpace(suggested) ? suggested.Trim()
        : "Новый отчёт";
}
