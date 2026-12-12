using System.Security.Cryptography;
using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Configs;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record RegisterCommand(string Email, string Password, string Name) : IRequest<Guid?>;

internal sealed class RegisterCommandHandler(
    IIdentityRepository repository,
    IPasswordHasher<UserAccount> passwordHasher,
    IEmailConfirmationQueue emailQueue,
    IOptions<IdentityConfig> identityConfigOptions,
    TimeProvider timeProvider,
    ILogger<RegisterCommandHandler> logger)
    : IRequestHandler<RegisterCommand, Guid?>
{
    public async Task<Guid?> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var config = identityConfigOptions.Value;
        var email = command.Email.Trim();
        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = command.Name.Trim(),
            CreatedAt = now,
            EmailConfirmedAt = null
        };
        account.PasswordHash = passwordHasher.HashPassword(account, command.Password);

        var rawToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var confirmationToken = new EmailConfirmationToken
        {
            Id = Guid.NewGuid(),
            UserId = account.Id,
            TokenHash = TokenIssuer.HashRefreshToken(rawToken),
            CreatedAt = now,
            ExpiresAt = now.AddHours(config.EmailConfirmationTokenHours)
        };

        if (!await repository.TryAddAccountAsync(account, confirmationToken, cancellationToken))
        {
            return null;
        }

        if (!emailQueue.TryEnqueue(new EmailConfirmationEmailJob(
            account.Email,
            account.DisplayName,
            rawToken,
            config.EmailConfirmationTokenHours)))
        {
            logger.LogError("Не удалось поставить письмо подтверждения почты в очередь для пользователя {UserId}.", account.Id);
        }

        return account.Id;
    }
}
