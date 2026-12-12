using System.Net.ServerSentEvents;
using HrAssistant.Features.AnalyticsAgent.Streaming;
using HrAssistant.Features.Common.Contracts;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Queries;

internal sealed record StreamAnalyticsQuery(
    string ConversationId,
    string RunId,
    string OwnerId,
    string Question,
    IReadOnlyList<ConversationTurn> History) : IStreamRequest<SseItem<object>>;

internal sealed class StreamAnalyticsQueryHandler(IAiAgent agent, AgentSseStream stream)
    : IStreamRequestHandler<StreamAnalyticsQuery, SseItem<object>>
{
    public IAsyncEnumerable<SseItem<object>> Handle(StreamAnalyticsQuery request, CancellationToken cancellationToken) =>
        stream.ReadAsync(
            request.ConversationId,
            request.RunId,
            request.OwnerId,
            request.Question,
            agent.StreamAsync(request.Question, request.History, cancellationToken),
            cancellationToken);
}
