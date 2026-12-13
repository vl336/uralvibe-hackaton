using System.Security.Cryptography;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Repositories;
using MediatR;

namespace HrAssistant.Features.Dashboards.Commands;

internal sealed record ShareDashboardCommand(string Id) : IRequest<DashboardShareResponse>;

internal sealed class ShareDashboardHandler(DashboardRepository repository)
    : IRequestHandler<ShareDashboardCommand, DashboardShareResponse>
{
    public async Task<DashboardShareResponse> Handle(ShareDashboardCommand command, CancellationToken cancellationToken)
    {
        var entry = await repository.GetAsync(command.Id, cancellationToken);
        if (!entry.CanShare)
        {
            throw new AgentException("Недостаточно прав для выдачи ссылки на дашборд.", StatusCodes.Status403Forbidden);
        }

        entry.Board.ShareToken ??= Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await repository.CommitAsync(cancellationToken);
        return new DashboardShareResponse(entry.Board.ShareToken);
    }
}
