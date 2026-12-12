namespace HrAssistant.Features.Common.Contracts;

public interface IAiAgent
{
    Task<AiAgentResult> AskAsync(string question, CancellationToken cancellationToken) =>
        AskAsync(question, [], cancellationToken);

    Task<AiAgentResult> AskAsync(
        string question,
        IReadOnlyList<ConversationTurn> history,
        CancellationToken cancellationToken);

    IAsyncEnumerable<AgentStreamEvent> StreamAsync(string question, CancellationToken cancellationToken) =>
        StreamAsync(question, [], cancellationToken);

    IAsyncEnumerable<AgentStreamEvent> StreamAsync(
        string question,
        IReadOnlyList<ConversationTurn> history,
        CancellationToken cancellationToken);
}
