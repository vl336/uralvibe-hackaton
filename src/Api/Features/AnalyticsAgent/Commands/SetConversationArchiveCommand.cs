using HrAssistant.Features.AnalyticsAgent.Repositories;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Commands;

internal sealed record SetConversationArchiveCommand(Guid ConversationId, bool Archived) : IRequest<bool>;

internal sealed class SetConversationArchiveHandler(ConversationRepository conversations)
    : IRequestHandler<SetConversationArchiveCommand, bool>
{
    public Task<bool> Handle(SetConversationArchiveCommand request, CancellationToken cancellationToken) =>
        conversations.SetArchivedAsync(request.ConversationId, request.Archived, cancellationToken);
}
