using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Queries;

internal sealed record ListConversationsQuery(int Offset, int Limit) : IRequest<List<ConversationSummaryResponse>>;

internal sealed class ListConversationsHandler(ConversationRepository conversations)
    : IRequestHandler<ListConversationsQuery, List<ConversationSummaryResponse>>
{
    public Task<List<ConversationSummaryResponse>> Handle(
        ListConversationsQuery request, CancellationToken cancellationToken) =>
        conversations.ListAsync(request.Offset, request.Limit, cancellationToken);
}
