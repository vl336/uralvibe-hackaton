using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Queries;

internal sealed record GetCurrentUserQuery(Guid UserId) : IRequest<AccountProfile?>;

internal sealed class GetCurrentUserQueryHandler(IIdentityRepository repository)
    : IRequestHandler<GetCurrentUserQuery, AccountProfile?>
{
    public Task<AccountProfile?> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken) =>
        repository.FindActiveProfileAsync(query.UserId, cancellationToken);
}
