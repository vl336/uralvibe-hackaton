using HrAssistant.Features.Dashboards.Repositories;
using MediatR;

namespace HrAssistant.Features.Dashboards.Commands;

internal sealed record DeleteDashboardCommand(string Id) : IRequest;

internal sealed class DeleteDashboardHandler(DashboardRepository repository) : IRequestHandler<DeleteDashboardCommand>
{
    public async Task Handle(DeleteDashboardCommand command, CancellationToken cancellationToken)
    {
        var entry = await repository.GetAsync(command.Id, cancellationToken);
        await repository.DeleteAsync(entry.Board, cancellationToken);
    }
}
