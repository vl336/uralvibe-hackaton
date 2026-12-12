using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Models;

namespace HrAssistant.Features.IdentityAccess.Repositories;

internal interface IIdentityRepository
{
    Task<bool> TryAddAccountAsync(UserAccount account, CancellationToken cancellationToken);
    Task<UserAccount?> FindActiveAccountByEmailAsync(string email, CancellationToken cancellationToken);
    Task<AccountProfile?> FindActiveProfileAsync(Guid userId, CancellationToken cancellationToken);
    Task AddSessionAsync(UserAccount account, NewRefreshSession session, string? passwordHash, CancellationToken cancellationToken);
    Task<Guid?> RotateSessionAsync(string previousTokenHash, NewRefreshSession session, CancellationToken cancellationToken);
    Task RevokeSessionAsync(string tokenHash, DateTimeOffset revokedAt, CancellationToken cancellationToken);
    Task<bool> CreatePasswordResetTokenAsync(
        Guid userId,
        string tokenHash,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        TimeSpan cooldown,
        CancellationToken cancellationToken);
    Task<bool> ResetPasswordAsync(
        string tokenHash,
        DateTimeOffset now,
        Func<UserAccount, string> hashPassword,
        CancellationToken cancellationToken);
}
