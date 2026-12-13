using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record DeleteReportCommand(string ReportId) : IRequest;

internal sealed class DeleteReportHandler(ReportCatalogRepository reports, IReportAccessPolicy accessPolicy)
    : IRequestHandler<DeleteReportCommand>
{
    public async Task Handle(DeleteReportCommand command, CancellationToken cancellationToken)
    {
        var report = await reports.FindSavedAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);
        await accessPolicy.EnsureCanEditAsync(report, cancellationToken);
        await reports.DeleteAsync(report, cancellationToken);
    }
}
