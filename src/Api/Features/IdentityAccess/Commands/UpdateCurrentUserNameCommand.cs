using HrAssistant.Features.IdentityAccess.Models;
using HrAssistant.Features.IdentityAccess.Repositories;
using MediatR;

namespace HrAssistant.Features.IdentityAccess.Commands;

internal sealed record UpdateCurrentUserNameCommand(Guid UserId, string Name) : IRequest<AccountProfile?>;

internal sealed class UpdateCurrentUserNameHandler(IIdentityRepository repository)
    : IRequestHandler<UpdateCurrentUserNameCommand, AccountProfile?>
{
    public Task<AccountProfile?> Handle(UpdateCurrentUserNameCommand command, CancellationToken cancellationToken) =>
        repository.UpdateActiveProfileNameAsync(command.UserId, command.Name, cancellationToken);
}
