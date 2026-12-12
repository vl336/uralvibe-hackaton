using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record ReplaceUserRoleCommand(
    Guid UserId,
    string RoleCode,
    bool AllOrganizations,
    IReadOnlyList<OrganizationScopeDefinition> OrganizationScopes) : IRequest<bool>;

internal sealed class ReplaceUserRoleCommandHandler(IAccessRepository repository)
    : IRequestHandler<ReplaceUserRoleCommand, bool>
{
    public Task<bool> Handle(ReplaceUserRoleCommand command, CancellationToken cancellationToken) =>
        repository.ReplaceUserRoleAsync(
            command.UserId,
            command.RoleCode.Trim().ToUpperInvariant(),
            command.AllOrganizations,
            command.OrganizationScopes,
            cancellationToken);
}
