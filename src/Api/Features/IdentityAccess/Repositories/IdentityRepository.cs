using System.Data;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Helpers;
using HrAssistant.Features.IdentityAccess.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HrAssistant.Features.IdentityAccess.Repositories;

internal sealed class IdentityRepository(HrAssistantDbContext dbContext) : IIdentityRepository
{
    public async Task<bool> TryAddAccountAsync(UserAccount account, CancellationToken cancellationToken)
    {
        dbContext.UserAccounts.Add(account);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_user_accounts_email_lower" })
        {
            dbContext.Entry(account).State = EntityState.Detached;
            return false;
        }
    }

    public Task<UserAccount?> FindActiveAccountByEmailAsync(string email, CancellationToken cancellationToken) =>
        dbContext.UserAccounts.AsNoTracking().SingleOrDefaultAsync(
            account => account.Email.ToLower() == email.ToLower() && account.Status == "active", cancellationToken);

    public async Task<AccountProfile?> FindActiveProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await (
            from account in dbContext.UserAccounts.AsNoTracking()
            where account.Id == userId && account.Status == "active"
            join role in dbContext.AccessRoles on account.Role equals role.Code
            join scope in dbContext.UserRoleScopes on account.Id equals scope.UserId into scopes
            from scope in scopes.DefaultIfEmpty()
            select new
            {
                account.Id, account.Email, account.DisplayName, account.Role,
                role.Permissions, role.DataGrants,
                AllOrganizations = (bool?)scope.AllOrganizations,
                scope.OrganizationScopes
            }).SingleOrDefaultAsync(cancellationToken);

        if (profile is null)
        {
            return null;
        }

        var access = AnalyticsAccessResolver.Resolve(profile.Role, profile.Permissions, profile.DataGrants,
            profile.AllOrganizations, profile.OrganizationScopes);
        return new AccountProfile(profile.Id, profile.Email, profile.DisplayName, profile.Role, access);
    }

    public async Task AddSessionAsync(
        UserAccount account, NewRefreshSession session, string? passwordHash, CancellationToken cancellationToken)
    {
        if (passwordHash is null)
        {
            dbContext.RefreshSessions.Add(CreateSession(account.Id, session));
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.UserAccounts
            .Where(user => user.Id == account.Id && user.PasswordHash == account.PasswordHash)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.PasswordHash, passwordHash), cancellationToken);
        dbContext.RefreshSessions.Add(CreateSession(account.Id, session));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<Guid?> RotateSessionAsync(
        string previousTokenHash, NewRefreshSession session, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var previous = await dbContext.RefreshSessions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TokenHash == previousTokenHash, cancellationToken);
        if (previous is null || previous.ExpiresAt <= session.CreatedAt)
        {
            return null;
        }

        if (previous.RevokedAt is not null)
        {
            await RevokeUserSessionsAsync(previous.UserId, session.CreatedAt, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var active = await dbContext.UserAccounts.AnyAsync(
            account => account.Id == previous.UserId && account.Status == "active", cancellationToken);
        if (!active)
        {
            return null;
        }

        var updatedCount = await dbContext.RefreshSessions
            .Where(item => item.Id == previous.Id && item.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, session.CreatedAt), cancellationToken);
        if (updatedCount != 1)
        {
            await RevokeUserSessionsAsync(previous.UserId, session.CreatedAt, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var replacement = CreateSession(previous.UserId, session);
        dbContext.RefreshSessions.Add(replacement);
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.RefreshSessions.Where(item => item.Id == previous.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ReplacedBySessionId, replacement.Id), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return previous.UserId;
    }

    public Task RevokeSessionAsync(string tokenHash, DateTimeOffset revokedAt, CancellationToken cancellationToken) =>
        dbContext.RefreshSessions.Where(item => item.TokenHash == tokenHash && item.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, revokedAt), cancellationToken);

    public async Task<bool> CreatePasswordResetTokenAsync(
        Guid userId,
        string tokenHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        TimeSpan cooldown,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var activeTokens = await dbContext.PasswordResetTokens.AsNoTracking()
            .Where(token => token.UserId == userId && token.UsedAt == null)
            .ToListAsync(cancellationToken);

        if (cooldown > TimeSpan.Zero && activeTokens.Any(token => token.CreatedAt > createdAt - cooldown && token.ExpiresAt > createdAt))
        {
            return false;
        }

        await dbContext.PasswordResetTokens
            .Where(token => token.UserId == userId && token.UsedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.UsedAt, createdAt), cancellationToken);

        dbContext.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ResetPasswordAsync(
        string tokenHash,
        DateTimeOffset now,
        Func<UserAccount, string> hashPassword,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var token = await dbContext.PasswordResetTokens.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
        if (token is null || token.UsedAt is not null || token.ExpiresAt <= now)
        {
            return false;
        }

        var account = await dbContext.UserAccounts.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == token.UserId && user.Status == "active", cancellationToken);
        if (account is null)
        {
            return false;
        }

        var updatedCount = await dbContext.PasswordResetTokens
            .Where(item => item.Id == token.Id && item.UsedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.UsedAt, now), cancellationToken);
        if (updatedCount != 1)
        {
            return false;
        }

        var newPasswordHash = hashPassword(account);
        await dbContext.UserAccounts
            .Where(user => user.Id == account.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.PasswordHash, newPasswordHash), cancellationToken);

        await RevokeUserSessionsAsync(account.Id, now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private Task RevokeUserSessionsAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken) =>
        dbContext.RefreshSessions.Where(item => item.UserId == userId && item.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAt, revokedAt), cancellationToken);

    private static RefreshSession CreateSession(Guid userId, NewRefreshSession session) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        TokenHash = session.TokenHash,
        CreatedAt = session.CreatedAt,
        ExpiresAt = session.ExpiresAt
    };
}
