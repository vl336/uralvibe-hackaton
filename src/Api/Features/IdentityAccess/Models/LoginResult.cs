namespace HrAssistant.Features.IdentityAccess.Models;

internal enum LoginStatus
{
    Success,
    InvalidCredentials,
    EmailNotConfirmed
}

internal sealed record LoginResult(LoginStatus Status, IssuedTokens? Tokens = null);
