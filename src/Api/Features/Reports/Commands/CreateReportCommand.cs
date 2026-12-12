using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Repositories;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record CreateReportCommand(string Title) : IRequest<ReportResponse>;

internal sealed class CreateReportHandler(ReportRepository reports) : IRequestHandler<CreateReportCommand, ReportResponse>
{
    public async Task<ReportResponse> Handle(CreateReportCommand request, CancellationToken cancellationToken)
    {
        var report = await reports.CreateAsync(request.Title.Trim(), cancellationToken);
        return new ReportResponse(report.Id, report.Title, []);
    }
}
