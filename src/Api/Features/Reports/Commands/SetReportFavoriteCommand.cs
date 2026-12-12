using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Repositories;
using HrAssistant.Features.Reports.Services;
using MediatR;

namespace HrAssistant.Features.Reports.Commands;

internal sealed record SetReportFavoriteCommand(string ReportId, bool Favorite) : IRequest;

internal sealed class SetReportFavoriteHandler(ReportCatalogRepository reports, IReportAccessPolicy accessPolicy)
    : IRequestHandler<SetReportFavoriteCommand>
{
    public async Task Handle(SetReportFavoriteCommand command, CancellationToken cancellationToken)
    {
        var report = await reports.FindSavedAsync(command.ReportId, cancellationToken)
            ?? throw new ReportNotFoundException(command.ReportId);
        await accessPolicy.EnsureCanReadAsync(report, cancellationToken);
        await reports.SetFavoriteAsync(report.Id, command.Favorite, cancellationToken);
    }
}
