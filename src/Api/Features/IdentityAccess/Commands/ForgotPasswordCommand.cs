using System.Security.Cryptography;
using HrAssistant.Features.IdentityAccess.Configs;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record ForgotPasswordCommand(string Email) : IRequest;

internal sealed class ForgotPasswordCommandHandler(
    IIdentityRepository repository,
    IPasswordResetEmailQueue emailQueue,
    IOptions<IdentityConfig> identityConfigOptions,
    TimeProvider timeProvider) : IRequestHandler<ForgotPasswordCommand>
{
    public async Task Handle(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        var email = command.Email.Trim();
        var account = await repository.FindActiveAccountByEmailAsync(email, cancellationToken);
        if (account is null || account.EmailConfirmedAt is null)
        {
            return;
        }

        var config = identityConfigOptions.Value;
        var now = timeProvider.GetUtcNow();
        var rawToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var tokenHash = TokenIssuer.HashRefreshToken(rawToken);
        var expiresAt = now.AddMinutes(config.PasswordResetTokenMinutes);
        var cooldown = TimeSpan.FromSeconds(config.PasswordResetCooldownSeconds);

        var created = await repository.CreatePasswordResetTokenAsync(
            account.Id, tokenHash, now, expiresAt, cooldown, cancellationToken);
        if (!created)
        {
            return;
        }

        emailQueue.TryEnqueue(new PasswordResetEmailJob(
            account.Email,
            account.DisplayName,
            rawToken,
            config.PasswordResetTokenMinutes));
    }
}
