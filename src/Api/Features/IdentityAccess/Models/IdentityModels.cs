namespace HrAssistant.Features.IdentityAccess.Models;

internal sealed record AccountProfile(Guid Id, string Email, string Name, string Role);

internal sealed record NewRefreshSession(string TokenHash, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

internal sealed record IssuedTokens(
    string AccessToken, string RefreshToken, int ExpiresIn, DateTimeOffset RefreshExpiresAt);
