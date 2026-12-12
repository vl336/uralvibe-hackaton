using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record LoginCommand(string Email, string Password) : IRequest<IssuedTokens?>;

internal sealed class LoginCommandHandler(
    IIdentityRepository repository, IPasswordHasher<UserAccount> passwordHasher, TokenIssuer issuer)
    : IRequestHandler<LoginCommand, IssuedTokens?>
{
    public async Task<IssuedTokens?> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var account = await repository.FindActiveAccountByEmailAsync(
            command.Email.Trim(), cancellationToken);
        if (account is null)
        {
            return null;
        }

        var verification = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, command.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return null;
        }

        var passwordHash = verification == PasswordVerificationResult.SuccessRehashNeeded
            ? passwordHasher.HashPassword(account, command.Password)
            : null;
        var (token, session) = issuer.CreateRefreshSession();
        await repository.AddSessionAsync(account, session, passwordHash, cancellationToken);
        return issuer.Issue(account.Id, token, session);
    }
}
