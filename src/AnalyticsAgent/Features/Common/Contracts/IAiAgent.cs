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

    internal IAsyncEnumerable<AgentStreamEvent> StreamAsync(
        string question,
        IReadOnlyList<ConversationTurn> history,
        bool allowMetricQueries,
        CancellationToken cancellationToken) =>
        allowMetricQueries
            ? StreamAsync(question, history, cancellationToken)
            : throw new NotSupportedException("Агент не поддерживает запрет расчёта показателей.");
}
