using System.Security.Cryptography;
using HrAssistant.Features.IdentityAccess.Configs;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record ResendEmailConfirmationCommand(string Email) : IRequest;

internal sealed class ResendEmailConfirmationCommandHandler(
    IIdentityRepository repository,
    IEmailConfirmationQueue emailQueue,
    IOptions<IdentityConfig> identityConfigOptions,
    TimeProvider timeProvider,
    ILogger<ResendEmailConfirmationCommandHandler> logger) : IRequestHandler<ResendEmailConfirmationCommand>
{
    public async Task Handle(ResendEmailConfirmationCommand command, CancellationToken cancellationToken)
    {
        var email = command.Email.Trim();
        var account = await repository.FindActiveAccountByEmailAsync(email, cancellationToken);
        if (account is null || account.EmailConfirmedAt is not null)
        {
            return;
        }

        var config = identityConfigOptions.Value;
        var now = timeProvider.GetUtcNow();
        var rawToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var tokenHash = TokenIssuer.HashRefreshToken(rawToken);
        var expiresAt = now.AddHours(config.EmailConfirmationTokenHours);
        var cooldown = TimeSpan.FromSeconds(config.EmailConfirmationCooldownSeconds);

        var created = await repository.CreateEmailConfirmationTokenAsync(
            account.Id, tokenHash, now, expiresAt, cooldown, cancellationToken);
        if (!created)
        {
            return;
        }

        if (!emailQueue.TryEnqueue(new EmailConfirmationEmailJob(
            account.Email,
            account.DisplayName,
            rawToken,
            config.EmailConfirmationTokenHours)))
        {
            logger.LogError("Не удалось поставить повторное письмо подтверждения почты в очередь для пользователя {UserId}.", account.Id);
        }
    }
}
