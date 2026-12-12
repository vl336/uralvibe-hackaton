using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Queries;

internal sealed record GetAdminUsersQuery : IRequest<IReadOnlyList<AdminUserProfile>>;

internal sealed class GetAdminUsersQueryHandler(IAccessRepository repository)
    : IRequestHandler<GetAdminUsersQuery, IReadOnlyList<AdminUserProfile>>
{
    public Task<IReadOnlyList<AdminUserProfile>> Handle(
        GetAdminUsersQuery query, CancellationToken cancellationToken) =>
        repository.GetUsersAsync(cancellationToken);
}
