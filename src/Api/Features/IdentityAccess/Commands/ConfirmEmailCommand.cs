using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record ConfirmEmailCommand(string Token) : IRequest<bool>;

internal sealed class ConfirmEmailCommandHandler(
    IIdentityRepository repository,
    TimeProvider timeProvider) : IRequestHandler<ConfirmEmailCommand, bool>
{
    public Task<bool> Handle(ConfirmEmailCommand command, CancellationToken cancellationToken)
    {
        var tokenHash = TokenIssuer.HashRefreshToken(command.Token.Trim());
        var now = timeProvider.GetUtcNow();
        return repository.ConfirmEmailAsync(tokenHash, now, cancellationToken);
    }
}
