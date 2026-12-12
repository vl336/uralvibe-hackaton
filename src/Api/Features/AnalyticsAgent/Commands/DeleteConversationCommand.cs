using HrAssistant.Features.AnalyticsAgent.Repositories;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Commands;

internal sealed record DeleteConversationCommand(Guid ConversationId) : IRequest<bool>;

internal sealed class DeleteConversationHandler(ConversationRepository conversations)
    : IRequestHandler<DeleteConversationCommand, bool>
{
    public Task<bool> Handle(DeleteConversationCommand request, CancellationToken cancellationToken) =>
        conversations.DeleteAsync(request.ConversationId, cancellationToken);
}
