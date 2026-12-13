namespace HrAssistant.Features.Common.Contracts;

public sealed record ConversationTurn(string Question, string Answer, bool NeedsClarification = false);
