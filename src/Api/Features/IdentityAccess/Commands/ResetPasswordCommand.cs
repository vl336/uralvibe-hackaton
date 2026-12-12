using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record ResetPasswordCommand(string Token, string NewPassword) : IRequest<bool>;

internal sealed class ResetPasswordCommandHandler(
    IIdentityRepository repository,
    IPasswordHasher<UserAccount> passwordHasher,
    TimeProvider timeProvider) : IRequestHandler<ResetPasswordCommand, bool>
{
    public Task<bool> Handle(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        var tokenHash = TokenIssuer.HashRefreshToken(command.Token.Trim());
        var now = timeProvider.GetUtcNow();
        return repository.ResetPasswordAsync(
            tokenHash,
            now,
            account => passwordHasher.HashPassword(account, command.NewPassword),
            cancellationToken);
    }
}
