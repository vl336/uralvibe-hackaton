using HrAssistant.Features.AnalyticsAgent.Repositories;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Commands;

internal sealed record RenameConversationCommand(Guid ConversationId, string Title) : IRequest<bool>;

internal sealed class RenameConversationHandler(ConversationRepository conversations)
    : IRequestHandler<RenameConversationCommand, bool>
{
    public Task<bool> Handle(RenameConversationCommand request, CancellationToken cancellationToken) =>
        conversations.RenameAsync(request.ConversationId, request.Title, cancellationToken);
}
