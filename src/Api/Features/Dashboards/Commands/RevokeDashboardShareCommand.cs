using HrAssistant.Features.Dashboards.Repositories;
using MediatR;

namespace HrAssistant.Features.Dashboards.Commands;

internal sealed record RevokeDashboardShareCommand(string Id) : IRequest;

internal sealed class RevokeDashboardShareHandler(DashboardRepository repository)
    : IRequestHandler<RevokeDashboardShareCommand>
{
    public async Task Handle(RevokeDashboardShareCommand command, CancellationToken cancellationToken)
    {
        var entry = await repository.GetAsync(command.Id, cancellationToken);
        entry.Board.ShareToken = null;
        await repository.CommitAsync(cancellationToken);
    }
}
