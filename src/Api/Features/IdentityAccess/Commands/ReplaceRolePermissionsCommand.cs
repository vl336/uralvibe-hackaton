using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record ReplaceRolePermissionsCommand(
    string RoleCode,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<DataGrantDefinition> DataGrants) : IRequest<bool>;

internal sealed class ReplaceRolePermissionsCommandHandler(IAccessRepository repository)
    : IRequestHandler<ReplaceRolePermissionsCommand, bool>
{
    public Task<bool> Handle(ReplaceRolePermissionsCommand command, CancellationToken cancellationToken)
    {
        var dataGrants = command.DataGrants.Select(grant => new DataGrantDefinition(SourceKey: grant.SourceKey.Trim(), AllowedColumns: grant.AllowedColumns.Select(value => value.Trim()).Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal).ToArray(),
            AllowedMetrics: grant.AllowedMetrics.Select(value => value.Trim()).Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal).ToArray(),
            Operation: grant.Operation.Trim().ToLowerInvariant())).ToArray();

        return repository.ReplaceRolePermissionsAsync(
            command.RoleCode.Trim().ToUpperInvariant(),
            command.Permissions.Select(permission => permission.Trim()).Distinct(StringComparer.Ordinal)
                .OrderBy(permission => permission, StringComparer.Ordinal).ToArray(),
            dataGrants,
            cancellationToken);
    }
}
