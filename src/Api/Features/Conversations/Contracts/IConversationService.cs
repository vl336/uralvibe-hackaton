using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.Conversations.Contracts;

public interface IConversationService
{
    Task<StartedConversationRun> StartRunAsync(
        string? conversationId,
        string question,
        string ownerId,
        CancellationToken cancellationToken);

    Task CompleteRunAsync(
        string runId,
        string assistantContent,
        bool needsClarification,
        string? resultId,
        CancellationToken cancellationToken);

    Task FailRunAsync(
        string runId,
        string status,
        string? errorMessage,
        CancellationToken cancellationToken);
}

public sealed record StartedConversationRun(
    string ConversationId,
    string RunId,
    IReadOnlyList<ConversationTurn> History);
