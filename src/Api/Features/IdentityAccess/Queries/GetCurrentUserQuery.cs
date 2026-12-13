using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Queries;

internal sealed record GetCurrentUserQuery(Guid UserId) : IRequest<AccountProfile?>;

internal sealed class GetCurrentUserQueryHandler(
    IIdentityRepository repository, AnalyticsAccessProvider access, IOrganizationDirectory directory)
    : IRequestHandler<GetCurrentUserQuery, AccountProfile?>
{
    public async Task<AccountProfile?> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        if (access.Profile is { } cached && cached.Id == query.UserId) return cached;
        var profile = await repository.FindActiveProfileAsync(query.UserId, cancellationToken);
        if (profile is null || profile.Access.Organizations.Count == 0) return profile;

        // Старые назначения могут ссылаться на подразделения до реорганизации.
        var ids = profile.Access.Organizations.Select(scope => scope.OrganizationUnitId);
        var valid = directory.ContainsAllIncludingHistorical(ids, cancellationToken);
        return valid ? profile : profile with { Access = AnalyticsAccess.Denied };
    }
}
