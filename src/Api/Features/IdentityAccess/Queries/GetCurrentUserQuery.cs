using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Queries;

internal sealed record GetCurrentUserQuery(Guid UserId) : IRequest<AccountProfile?>;

internal sealed class GetCurrentUserQueryHandler(IIdentityRepository repository, AnalyticsAccessProvider access)
    : IRequestHandler<GetCurrentUserQuery, AccountProfile?>
{
    public Task<AccountProfile?> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken) =>
        access.Profile is { } profile && profile.Id == query.UserId
            ? Task.FromResult<AccountProfile?>(profile)
            : repository.FindActiveProfileAsync(query.UserId, cancellationToken);
}
