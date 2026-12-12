using HrAssistant.Features.Common.Contracts;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Queries;

internal sealed record StreamAnalyticsQuery(
    string Question,
    IReadOnlyList<ConversationTurn> History) : IStreamRequest<AgentStreamEvent>;

internal sealed class StreamAnalyticsQueryHandler(IAiAgent agent)
    : IStreamRequestHandler<StreamAnalyticsQuery, AgentStreamEvent>
{
    public IAsyncEnumerable<AgentStreamEvent> Handle(StreamAnalyticsQuery request, CancellationToken cancellationToken) =>
        agent.StreamAsync(request.Question, request.History, cancellationToken);
}
