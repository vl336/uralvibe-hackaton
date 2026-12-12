using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.IdentityAccess.Repositories;

internal sealed class AccessRepository(HrAssistantDbContext dbContext) : IAccessRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<AdminUserProfile>> GetUsersAsync(CancellationToken cancellationToken)
    {
        var users = await dbContext.UserAccounts.AsNoTracking()
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Email)
            .Select(user => new { user.Id, user.Email, Name = user.DisplayName, user.Role })
            .ToListAsync(cancellationToken);

        var assignments = await dbContext.UserRoleAssignments.AsNoTracking()
            .OrderBy(assignment => assignment.RoleCode)
            .ToListAsync(cancellationToken);
        var assignmentsByUser = assignments.ToLookup(assignment => assignment.UserId);

        return users.Select(user => new AdminUserProfile(
                user.Id,
                user.Email,
                user.Name,
                user.Role,
                assignmentsByUser[user.Id]
                    .Select(assignment => new RoleAssignmentDefinition(
                        assignment.RoleCode,
                        assignment.AllOrganizations,
                        JsonSerializer.Deserialize<OrganizationScopeDefinition[]>(
                            assignment.OrganizationScopes, JsonOptions) ?? []))
                    .ToArray()))
            .ToArray();
    }

    public async Task<IReadOnlyList<AccessRoleDefinition>> GetRolesAsync(CancellationToken cancellationToken)
    {
        var roles = await dbContext.AccessRoles.AsNoTracking()
            .OrderBy(role => role.Code)
            .ToListAsync(cancellationToken);

        return roles.Select(role => new AccessRoleDefinition(
                role.Code,
                role.Name,
                role.Permissions.OrderBy(permission => permission, StringComparer.Ordinal).ToArray(),
                JsonSerializer.Deserialize<DataGrantDefinition[]>(role.DataGrants, JsonOptions) ?? []))
            .ToArray();
    }

    public async Task<bool> ReplaceUserRolesAsync(
        Guid userId,
        IReadOnlyList<RoleAssignmentDefinition> assignments,
        CancellationToken cancellationToken)
    {
        var userExists = await dbContext.UserAccounts.AnyAsync(user => user.Id == userId, cancellationToken);
        var roleCodes = assignments.Select(assignment => assignment.RoleCode).Distinct().ToArray();
        var existingRoles = await dbContext.AccessRoles.CountAsync(
            role => ((IEnumerable<string>)roleCodes).Contains(role.Code), cancellationToken);
        if (!userExists || existingRoles != roleCodes.Length)
        {
            return false;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.UserRoleAssignments
            .Where(assignment => assignment.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        dbContext.UserRoleAssignments.AddRange(assignments.Select(assignment => new UserRoleAssignment
        {
            UserId = userId,
            RoleCode = assignment.RoleCode,
            AllOrganizations = assignment.AllOrganizations,
            OrganizationScopes = JsonSerializer.Serialize(assignment.OrganizationScopes, JsonOptions)
        }));

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ReplaceRolePermissionsAsync(
        string roleCode,
        IReadOnlyList<string> permissions,
        IReadOnlyList<DataGrantDefinition> dataGrants,
        CancellationToken cancellationToken)
    {
        var role = await dbContext.AccessRoles.SingleOrDefaultAsync(
            item => item.Code == roleCode, cancellationToken);
        if (role is null)
        {
            return false;
        }

        role.Permissions = permissions.Order(StringComparer.Ordinal).ToArray();
        role.DataGrants = JsonSerializer.Serialize(dataGrants, JsonOptions);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
