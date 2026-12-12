using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record RefreshSessionCommand(string? RefreshToken) : IRequest<IssuedTokens?>;

internal sealed class RefreshSessionCommandHandler(IIdentityRepository repository, TokenIssuer issuer)
    : IRequestHandler<RefreshSessionCommand, IssuedTokens?>
{
    public async Task<IssuedTokens?> Handle(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return null;
        }

        var (token, session) = issuer.CreateRefreshSession();
        var userId = await repository.RotateSessionAsync(
            TokenIssuer.HashRefreshToken(command.RefreshToken), session, cancellationToken);
        return userId is { } id ? issuer.Issue(id, token, session) : null;
    }
}
