using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record LogoutCommand(string? RefreshToken) : IRequest;

internal sealed class LogoutCommandHandler(IIdentityRepository repository) : IRequestHandler<LogoutCommand>
{
    public Task Handle(LogoutCommand command, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(command.RefreshToken)
            ? Task.CompletedTask
            : repository.RevokeSessionAsync(
                TokenIssuer.HashRefreshToken(command.RefreshToken), DateTimeOffset.UtcNow, cancellationToken);
}
