using System.Net.ServerSentEvents;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Streaming;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Usage.Contracts;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Commands;

internal sealed record StreamAnalyticsCommand(string Question, Guid? ConversationId)
    : IRequest<IAsyncEnumerable<SseItem<object>>?>;

internal sealed class StreamAnalyticsCommandHandler(
    ConversationRepository conversations,
    CachedAgentStream agent,
    ITypicalQuestions typicalQuestions,
    AnalyticsResultService results,
    IQuestionTopicClassifier topics,
    AgentSseStream stream) : IRequestHandler<StreamAnalyticsCommand, IAsyncEnumerable<SseItem<object>>?>
{
    public async Task<IAsyncEnumerable<SseItem<object>>?> Handle(
        StreamAnalyticsCommand request, CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var conversation = await conversations.OpenAsync(request.ConversationId, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        var typicalId = typicalQuestions.FindId(request.Question);
        // Модель и ключ кэша должны опираться на одинаковые фильтры, включая ответ на уточнение.
        var clarifying = conversation.Entries.MaxBy(entry => entry.Position)?.NeedsClarification == true;
        ConversationTurn[] history = !clarifying && typicalQuestions.IsStandalone(typicalId)
            ? []
            : conversation.Entries.OrderBy(entry => entry.Position)
                .Select(entry => new ConversationTurn(entry.Question, entry.Answer, entry.NeedsClarification))
                .ToArray();
        var topic = topics.Classify(request.Question, history);
        var run = await conversations.StartRunAsync(conversation, startedAt, typicalId, topic, cancellationToken);
        var updates = agent.StreamAsync(conversation, run, request.Question, history, cancellationToken);
        return stream.ReadAsync(updates,
            (result, token) => results.SaveAsync(conversation, run, request.Question, result, token),
            (status, error, token) => conversations.FinishUnsuccessfulRunAsync(run, status, error, token),
            cancellationToken);
    }
}
