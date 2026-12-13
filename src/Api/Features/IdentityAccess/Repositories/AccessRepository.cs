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

        var scopes = await dbContext.UserRoleScopes.AsNoTracking()
            .ToDictionaryAsync(scope => scope.UserId, cancellationToken);

        return users.Select(user =>
        {
            scopes.TryGetValue(user.Id, out var userScope);
            return new AdminUserProfile(
                user.Id,
                user.Email,
                user.Name,
                user.Role,
                userScope?.AllOrganizations ?? user.Role is UserAccount.AdminRole or "HR",
                ReadScopes(userScope));
        }).ToArray();
    }

    public async Task<IReadOnlyList<AccessRoleDefinition>> GetRolesAsync(CancellationToken cancellationToken)
    {
        var roles = await dbContext.AccessRoles.AsNoTracking()
            .OrderBy(role => role.Code)
            .ToListAsync(cancellationToken);

        return roles.Select(ReadRole).ToArray();
    }

    public async Task<CurrentUserAccess?> FindCurrentUserAccessAsync(Guid userId, CancellationToken cancellationToken)
    {
        var access = await (
            from account in dbContext.UserAccounts.AsNoTracking()
            where account.Id == userId && account.Status == "active"
            join role in dbContext.AccessRoles.AsNoTracking() on account.Role equals role.Code
            join scope in dbContext.UserRoleScopes.AsNoTracking() on account.Id equals scope.UserId into scopes
            from userScope in scopes.DefaultIfEmpty()
            select new { Role = role, Scope = userScope })
            .SingleOrDefaultAsync(cancellationToken);

        return access is null
            ? null
            : new CurrentUserAccess(ReadRole(access.Role), access.Scope?.AllOrganizations ?? access.Role.Code is UserAccount.AdminRole or "HR", ReadScopes(access.Scope));
    }

    private static IReadOnlyList<OrganizationScopeDefinition> ReadScopes(UserRoleScope? scope) =>
        scope is null
            ? []
            : JsonSerializer.Deserialize<OrganizationScopeDefinition[]>(scope.OrganizationScopes, JsonOptions) ?? [];

    private static AccessRoleDefinition ReadRole(AccessRole role) => new(
        role.Code,
        role.Name,
        role.Permissions.Order(StringComparer.Ordinal).ToArray(),
        JsonSerializer.Deserialize<DataGrantDefinition[]>(role.DataGrants, JsonOptions) ?? []);

    public async Task<bool> ReplaceUserRoleAsync(
        Guid userId,
        string roleCode,
        bool allOrganizations,
        IReadOnlyList<OrganizationScopeDefinition> organizationScopes,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.UserAccounts.SingleOrDefaultAsync(
            account => account.Id == userId, cancellationToken);
        var roleExists = await dbContext.AccessRoles.AnyAsync(role => role.Code == roleCode, cancellationToken);
        if (user is null || !roleExists)
        {
            return false;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        user.Role = roleCode;
        var currentScope = await dbContext.UserRoleScopes.SingleOrDefaultAsync(
            scope => scope.UserId == userId, cancellationToken);
        if (!allOrganizations && organizationScopes.Count == 0)
        {
            if (currentScope is not null)
            {
                dbContext.UserRoleScopes.Remove(currentScope);
            }
        }
        else if (currentScope is null)
        {
            dbContext.UserRoleScopes.Add(new UserRoleScope
            {
                UserId = userId,
                AllOrganizations = allOrganizations,
                OrganizationScopes = JsonSerializer.Serialize(organizationScopes, JsonOptions)
            });
        }
        else
        {
            currentScope.AllOrganizations = allOrganizations;
            currentScope.OrganizationScopes = JsonSerializer.Serialize(organizationScopes, JsonOptions);
        }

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
