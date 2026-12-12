namespace HrAssistant.Features.Usage.Models;

internal sealed record JudgmentCandidate(
    string RunId, Guid ConversationId, int Position, string Question, string Answer);
