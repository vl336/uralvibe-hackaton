using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Commands;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.IdentityAccess.DTOs.Requests;
using HrAssistant.Features.IdentityAccess.DTOs.Responses;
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

    [HttpGet("roles")]
    [ProducesResponseType<AccessRolesResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await mediator.Send(new GetAccessRolesQuery(), cancellationToken);
        return Ok(new AccessRolesResponse(
            AccessRoleCatalog.PermissionCodes,
            roles.Select(ToResponse).ToArray()));
    }

    [HttpPut("users/{userId:guid}/roles")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReplaceUserRoles(
        Guid userId,
        [FromBody] ReplaceUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        var assignments = request.Assignments.Select(assignment => new RoleAssignmentDefinition(
            assignment.RoleCode,
            assignment.AllOrganizations,
            assignment.OrganizationScopes.Select(scope =>
                new OrganizationScopeDefinition(scope.OrganizationUnitId, scope.IncludeChildren)).ToArray())).ToArray();
        var updated = await mediator.Send(
            new ReplaceUserRolesCommand(userId, assignments), cancellationToken);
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
        user.AccountRole,
        user.Assignments.Select(assignment => new UserRoleAssignmentResponse(
            assignment.RoleCode,
            assignment.AllOrganizations,
            assignment.OrganizationScopes.Select(scope =>
                new OrganizationScopeResponse(scope.OrganizationUnitId, scope.IncludeChildren)).ToArray())).ToArray());

    private static AccessRoleResponse ToResponse(AccessRoleDefinition role) => new(
        role.Code,
        role.Name,
        role.Permissions,
        role.DataGrants.Select(grant => new DataGrantResponse(
            grant.SourceKey, grant.AllowedColumns, grant.AllowedMetrics, grant.Operation)).ToArray());

}
