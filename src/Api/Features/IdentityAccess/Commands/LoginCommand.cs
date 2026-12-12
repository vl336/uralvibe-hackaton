using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record LoginCommand(string Email, string Password) : IRequest<LoginResult>;

internal sealed class LoginCommandHandler(
    IIdentityRepository repository, IPasswordHasher<UserAccount> passwordHasher, TokenIssuer issuer)
    : IRequestHandler<LoginCommand, LoginResult>
{
    public async Task<LoginResult> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var account = await repository.FindActiveAccountByEmailAsync(
            command.Email.Trim(), cancellationToken);
        if (account is null)
        {
            return new LoginResult(LoginStatus.InvalidCredentials);
        }

        var verification = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, command.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return new LoginResult(LoginStatus.InvalidCredentials);
        }

        if (account.EmailConfirmedAt is null)
        {
            return new LoginResult(LoginStatus.EmailNotConfirmed);
        }

        var passwordHash = verification == PasswordVerificationResult.SuccessRehashNeeded
            ? passwordHasher.HashPassword(account, command.Password)
            : null;
        var (token, session) = issuer.CreateRefreshSession();
        await repository.AddSessionAsync(account, session, passwordHash, cancellationToken);
        return new LoginResult(LoginStatus.Success, issuer.Issue(account.Id, token, session));
    }
}
