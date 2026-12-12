using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record RegisterCommand(string Email, string Password, string Name) : IRequest<Guid?>;

internal sealed class RegisterCommandHandler(
    IIdentityRepository repository, IPasswordHasher<UserAccount> passwordHasher)
    : IRequestHandler<RegisterCommand, Guid?>
{
    public async Task<Guid?> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var email = command.Email.Trim();
        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = command.Name.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        account.PasswordHash = passwordHasher.HashPassword(account, command.Password);

        return await repository.TryAddAccountAsync(account, cancellationToken) ? account.Id : null;
    }
}
