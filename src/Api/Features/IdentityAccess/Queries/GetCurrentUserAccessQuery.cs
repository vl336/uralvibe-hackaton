using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Queries;

internal sealed record GetCurrentUserAccessQuery(Guid UserId) : IRequest<CurrentUserAccess?>;

internal sealed class GetCurrentUserAccessHandler(IAccessRepository repository)
    : IRequestHandler<GetCurrentUserAccessQuery, CurrentUserAccess?>
{
    public Task<CurrentUserAccess?> Handle(GetCurrentUserAccessQuery query, CancellationToken cancellationToken) =>
        repository.FindCurrentUserAccessAsync(query.UserId, cancellationToken);
}
