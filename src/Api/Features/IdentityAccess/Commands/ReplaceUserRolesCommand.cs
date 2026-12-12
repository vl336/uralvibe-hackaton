using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record ReplaceUserRolesCommand(
    Guid UserId,
    IReadOnlyList<RoleAssignmentDefinition> Assignments) : IRequest<bool>;

internal sealed class ReplaceUserRolesCommandHandler(IAccessRepository repository)
    : IRequestHandler<ReplaceUserRolesCommand, bool>
{
    public Task<bool> Handle(ReplaceUserRolesCommand command, CancellationToken cancellationToken)
    {
        var assignments = command.Assignments.Select(assignment => assignment with
        {
            RoleCode = assignment.RoleCode.Trim().ToUpperInvariant()
        }).ToArray();

        return repository.ReplaceUserRolesAsync(command.UserId, assignments, cancellationToken);
    }
}
