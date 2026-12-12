using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Queries;

internal sealed record GetAccessRolesQuery : IRequest<IReadOnlyList<AccessRoleDefinition>>;

internal sealed class GetAccessRolesQueryHandler(IAccessRepository repository)
    : IRequestHandler<GetAccessRolesQuery, IReadOnlyList<AccessRoleDefinition>>
{
    public Task<IReadOnlyList<AccessRoleDefinition>> Handle(
        GetAccessRolesQuery query, CancellationToken cancellationToken) =>
        repository.GetRolesAsync(cancellationToken);
}
