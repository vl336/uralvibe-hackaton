using HrAssistant.Features.Common.Contracts;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Queries;

internal sealed record GetOrganizationUnitsQuery : IRequest<IReadOnlyList<OrganizationUnit>>;

internal sealed class GetOrganizationUnitsHandler(IOrganizationDirectory directory)
    : IRequestHandler<GetOrganizationUnitsQuery, IReadOnlyList<OrganizationUnit>>
{
    public Task<IReadOnlyList<OrganizationUnit>> Handle(GetOrganizationUnitsQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(directory.Read(cancellationToken));
}
