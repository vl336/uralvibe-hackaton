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
    public async Task<bool> TryAddAccountAsync(
        UserAccount account,
        EmailConfirmationToken confirmationToken,
        CancellationToken cancellationToken)
    {
        dbContext.UserAccounts.Add(account);
        dbContext.EmailConfirmationTokens.Add(confirmationToken);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_user_accounts_email_lower" })
        {
            dbContext.Entry(account).State = EntityState.Detached;
            dbContext.Entry(confirmationToken).State = EntityState.Detached;
            return await TryReplaceUnconfirmedAccountAsync(account, confirmationToken, cancellationToken);
        }
    }

    private async Task<bool> TryReplaceUnconfirmedAccountAsync(
        UserAccount account,
        EmailConfirmationToken confirmationToken,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var existing = await dbContext.UserAccounts.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Email.ToLower() == account.Email.ToLower(), cancellationToken);
        if (existing is null || existing.Status != "active" || existing.EmailConfirmedAt is not null)
        {
            return false;
        }

        await dbContext.UserAccounts
            .Where(user => user.Id == existing.Id && user.EmailConfirmedAt == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(user => user.DisplayName, account.DisplayName)
                .SetProperty(user => user.PasswordHash, account.PasswordHash)
                .SetProperty(user => user.CreatedAt, account.CreatedAt), cancellationToken);

        await dbContext.EmailConfirmationTokens
            .Where(token => token.UserId == existing.Id && token.UsedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.UsedAt, confirmationToken.CreatedAt), cancellationToken);

        dbContext.EmailConfirmationTokens.Add(new EmailConfirmationToken
        {
            Id = confirmationToken.Id,
            UserId = existing.Id,
            TokenHash = confirmationToken.TokenHash,
            CreatedAt = confirmationToken.CreatedAt,
            ExpiresAt = confirmationToken.ExpiresAt
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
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

    public async Task<AccountProfile?> UpdateActiveProfileNameAsync(
        Guid userId, string name, CancellationToken cancellationToken)
    {
        var updated = await dbContext.UserAccounts
            .Where(account => account.Id == userId && account.Status == "active")
            .ExecuteUpdateAsync(update => update.SetProperty(account => account.DisplayName, name), cancellationToken);

        return updated == 0 ? null : await FindActiveProfileAsync(userId, cancellationToken);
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

    public Task<bool> CreatePasswordResetTokenAsync(
        Guid userId,
        string tokenHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        TimeSpan cooldown,
        CancellationToken cancellationToken) =>
        CreateOneTimeTokenAsync(
            dbContext.PasswordResetTokens,
            token => token.UserId == userId && token.UsedAt == null,
            token => token.CreatedAt > createdAt - cooldown && token.ExpiresAt > createdAt,
            () => new PasswordResetToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = tokenHash,
                CreatedAt = createdAt,
                ExpiresAt = expiresAt
            },
            createdAt,
            cooldown,
            cancellationToken);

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

    public async Task<ChangePasswordStatus> ChangePasswordAsync(
        Guid userId,
        string? keepTokenHash,
        DateTimeOffset now,
        Func<UserAccount, string?> verifyAndHashPassword,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var account = await dbContext.UserAccounts.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == userId && user.Status == "active", cancellationToken);
        if (account is null)
        {
            return ChangePasswordStatus.UserNotFound;
        }

        var newPasswordHash = verifyAndHashPassword(account);
        if (newPasswordHash is null)
        {
            return ChangePasswordStatus.InvalidCurrentPassword;
        }

        await dbContext.UserAccounts
            .Where(user => user.Id == account.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.PasswordHash, newPasswordHash), cancellationToken);

        await RevokeOtherSessionsAsync(account.Id, keepTokenHash, now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ChangePasswordStatus.Success;
    }

    public Task<bool> CreateEmailConfirmationTokenAsync(
        Guid userId,
        string tokenHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        TimeSpan cooldown,
        CancellationToken cancellationToken) =>
        CreateOneTimeTokenAsync(
            dbContext.EmailConfirmationTokens,
            token => token.UserId == userId && token.UsedAt == null,
            token => token.CreatedAt > createdAt - cooldown && token.ExpiresAt > createdAt,
            () => new EmailConfirmationToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = tokenHash,
                CreatedAt = createdAt,
                ExpiresAt = expiresAt
            },
            createdAt,
            cooldown,
            cancellationToken);

    private async Task<bool> CreateOneTimeTokenAsync<TToken>(
        DbSet<TToken> set,
        System.Linq.Expressions.Expression<Func<TToken, bool>> activePredicate,
        Func<TToken, bool> cooldownHit,
        Func<TToken> createToken,
        DateTimeOffset createdAt,
        TimeSpan cooldown,
        CancellationToken cancellationToken) where TToken : class
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var activeTokens = await set.AsNoTracking()
                .Where(activePredicate)
                .ToListAsync(cancellationToken);

            if (cooldown > TimeSpan.Zero && activeTokens.Any(cooldownHit))
            {
                return false;
            }

            if (typeof(TToken) == typeof(PasswordResetToken))
            {
                await dbContext.PasswordResetTokens
                    .Where(activePredicate as System.Linq.Expressions.Expression<Func<PasswordResetToken, bool>> ?? (_ => false))
                    .ExecuteUpdateAsync(update => update.SetProperty(token => token.UsedAt, createdAt), cancellationToken);
            }
            else if (typeof(TToken) == typeof(EmailConfirmationToken))
            {
                await dbContext.EmailConfirmationTokens
                    .Where(activePredicate as System.Linq.Expressions.Expression<Func<EmailConfirmationToken, bool>> ?? (_ => false))
                    .ExecuteUpdateAsync(update => update.SetProperty(token => token.UsedAt, createdAt), cancellationToken);
            }

            set.Add(createToken());
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            return false;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.SerializationFailure })
        {
            return false;
        }
    }

    public async Task<bool> ConfirmEmailAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var token = await dbContext.EmailConfirmationTokens.AsNoTracking()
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

        var updatedCount = await dbContext.EmailConfirmationTokens
            .Where(item => item.Id == token.Id && item.UsedAt == null && item.ExpiresAt > now)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.UsedAt, now), cancellationToken);
        if (updatedCount != 1)
        {
            return false;
        }

        if (account.EmailConfirmedAt is null)
        {
            await dbContext.UserAccounts
                .Where(user => user.Id == account.Id && user.EmailConfirmedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(user => user.EmailConfirmedAt, now), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private Task RevokeUserSessionsAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken) =>
        RevokeOtherSessionsAsync(userId, keepTokenHash: null, revokedAt, cancellationToken);

    private Task RevokeOtherSessionsAsync(
        Guid userId,
        string? keepTokenHash,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken) =>
        dbContext.RefreshSessions
            .Where(item => item.UserId == userId
                && item.RevokedAt == null
                && (keepTokenHash == null || item.TokenHash != keepTokenHash))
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
