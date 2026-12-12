using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record ChangePasswordCommand(
    Guid UserId,
    string CurrentPassword,
    string NewPassword,
    string? CurrentRefreshToken) : IRequest<ChangePasswordStatus>;

internal sealed class ChangePasswordCommandHandler(
    IIdentityRepository repository,
    IPasswordHasher<UserAccount> passwordHasher,
    TimeProvider timeProvider) : IRequestHandler<ChangePasswordCommand, ChangePasswordStatus>
{
    public Task<ChangePasswordStatus> Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        var keepTokenHash = string.IsNullOrWhiteSpace(command.CurrentRefreshToken)
            ? null
            : TokenIssuer.HashRefreshToken(command.CurrentRefreshToken.Trim());
        var now = timeProvider.GetUtcNow();

        return repository.ChangePasswordAsync(
            command.UserId,
            keepTokenHash,
            now,
            account =>
            {
                var verification = passwordHasher.VerifyHashedPassword(
                    account,
                    account.PasswordHash,
                    command.CurrentPassword);
                if (verification == PasswordVerificationResult.Failed)
                {
                    return null;
                }

                return passwordHasher.HashPassword(account, command.NewPassword);
            },
            cancellationToken);
    }
}
