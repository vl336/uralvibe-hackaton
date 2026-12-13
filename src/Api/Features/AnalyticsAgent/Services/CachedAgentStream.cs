using System.Runtime.CompilerServices;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class CachedAgentStream(
    IAiAgent agent,
    AnswerCacheRepository cache,
    ConversationRepository conversations,
    ICurrentUserContext user,
    IAnalyticsDataVersion dataVersion,
    TimeProvider clock)
{
    public async IAsyncEnumerable<AgentStreamEvent> StreamAsync(
        Conversation conversation, AnalyticsRun run, string question, IReadOnlyList<ConversationTurn> history,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var key = cache.IsEnabled
            ? AnswerCacheKey.Create(conversation.OwnerId, conversation.AccessScope, user.Role,
                dataVersion.Current, DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), question,
                await conversations.CacheContextAsync(conversation, question, history, cancellationToken))
            : null;

        if (key is not null && await cache.FindAsync(key, conversation, cancellationToken) is { } hit)
        {
            run.CacheHit = true;
            run.CachedFromRunId = hit.RunId;
            yield return new AgentStreamCompleted(hit.Answer.ToResult());
            yield break;
        }

        await foreach (var update in agent.StreamAsync(question, history, cancellationToken))
        {
            if (update is AgentToolCompleted { Succeeded: false })
            {
                key = null;
            }

            if (key is not null && update is AgentStreamCompleted { Result: var result }
                && !result.NeedsClarification && result.DataSets.Count > 0 && !string.IsNullOrWhiteSpace(result.Answer))
            {
                cache.Stage(new CachedRun(key, run.Id, CachedAnswer.From(result)));
            }

            yield return update;
        }
    }
}
