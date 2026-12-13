using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Commands;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.IdentityAccess.DTOs.Requests;
using HrAssistant.Features.IdentityAccess.DTOs.Responses;
using HrAssistant.Features.IdentityAccess.Helpers;
using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.IdentityAccess.Controllers;

[ApiController]
[Authorize(Roles = UserAccount.AdminRole)]
[Route("api/admin")]
public sealed class AccessAdminController(IMediator mediator) : ControllerBase
{
    [HttpGet("users")]
    [ProducesResponseType<IReadOnlyList<AdminUserResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var users = await mediator.Send(new GetAdminUsersQuery(), cancellationToken);
        return Ok(users.Select(ToResponse).ToArray());
    }

    [HttpGet("organizations")]
    public async Task<IActionResult> GetOrganizations(CancellationToken cancellationToken) =>
        Ok(await mediator.Send(new GetOrganizationUnitsQuery(), cancellationToken));

    [HttpGet("roles")]
    [ProducesResponseType<AccessRolesResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await mediator.Send(new GetAccessRolesQuery(), cancellationToken);
        return Ok(new AccessRolesResponse(
            AccessRoleCatalog.PermissionCodes,
            roles.Select(AccessResponseMapper.ToResponse).ToArray()));
    }

    [HttpPut("users/{userId:guid}/roles")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReplaceUserRoles(
        Guid userId,
        [FromBody] ReplaceUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        var scopes = request.OrganizationScopes.Select(scope =>
            new OrganizationScopeDefinition(scope.OrganizationUnitId, scope.IncludeChildren)).ToArray();
        var updated = await mediator.Send(
            new ReplaceUserRoleCommand(userId, request.RoleCode, request.AllOrganizations, scopes), cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpPut("roles/{roleCode}/permissions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReplaceRolePermissions(
        string roleCode,
        [FromBody] ReplaceRolePermissionsRequest request,
        CancellationToken cancellationToken)
    {
        var dataGrants = request.DataGrants.Select(grant => new DataGrantDefinition(
            grant.SourceKey,
            grant.AllowedColumns,
            grant.AllowedMetrics,
            grant.Operation)).ToArray();
        var updated = await mediator.Send(new ReplaceRolePermissionsCommand(
            roleCode, request.Permissions, dataGrants), cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    private static AdminUserResponse ToResponse(AdminUserProfile user) => new(
        user.Id,
        user.Email,
        user.Name,
        user.RoleCode,
        user.AllOrganizations,
        user.OrganizationScopes.Select(AccessResponseMapper.ToResponse).ToArray());
}
