using System.Net.ServerSentEvents;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Streaming;
using HrAssistant.Features.Common.Contracts;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Commands;

internal sealed record StreamAnalyticsCommand(string Question, Guid? ConversationId)
    : IRequest<IAsyncEnumerable<SseItem<object>>?>;

internal sealed class StreamAnalyticsCommandHandler(
    ConversationRepository conversations,
    IAiAgent agent,
    AnalyticsResultService results,
    AgentSseStream stream) : IRequestHandler<StreamAnalyticsCommand, IAsyncEnumerable<SseItem<object>>?>
{
    public async Task<IAsyncEnumerable<SseItem<object>>?> Handle(
        StreamAnalyticsCommand request, CancellationToken cancellationToken)
    {
        var conversation = await conversations.OpenAsync(request.ConversationId, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        var history = conversation.Entries.OrderBy(entry => entry.Position)
            .Select(entry => new ConversationTurn(entry.Question, entry.Answer))
            .ToArray();
        var run = await conversations.StartRunAsync(conversation, cancellationToken);
        var updates = agent.StreamAsync(request.Question, history, cancellationToken);
        return stream.ReadAsync(updates,
            (result, token) => results.SaveAsync(conversation, run, request.Question, result, token),
            (status, error, token) => conversations.FinishUnsuccessfulRunAsync(run.Id, status, error, token),
            cancellationToken);
    }
}
