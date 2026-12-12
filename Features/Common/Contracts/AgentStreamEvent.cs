namespace HrAssistant.Features.Common.Contracts;

public abstract record AgentStreamEvent;

public sealed record AgentTextDelta(string Text, int Round) : AgentStreamEvent;

public sealed record AgentToolStarted(string Id, string Name) : AgentStreamEvent;

public sealed record AgentToolCompleted(string Id, string Name, bool Succeeded) : AgentStreamEvent;

public sealed record AgentStreamCompleted(AiAgentResult Result) : AgentStreamEvent;
