using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Repositories;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record CreateReportCommand(string? Title, string? ResultId = null) : IRequest<ReportResponse?>;

internal sealed class CreateReportHandler(ReportRepository reports, IResultChartReader results)
    : IRequestHandler<CreateReportCommand, ReportResponse?>
{
    public async Task<ReportResponse?> Handle(CreateReportCommand request, CancellationToken cancellationToken)
    {
        var title = request.Title;
        if (request.ResultId is { } resultId)
        {
            var source = await results.FindResultAsync(resultId, cancellationToken);
            if (source is null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                title = source.SuggestedReportTitle;
            }
        }

        var report = await reports.CreateAsync(
            string.IsNullOrWhiteSpace(title) ? "Новый отчёт" : title.Trim(), cancellationToken);
        return new ReportResponse(report.Id, report.Title, []);
    }
}
