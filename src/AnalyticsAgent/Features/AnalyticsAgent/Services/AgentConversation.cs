using HrAssistant.Features.AnalyticsAgent.Constants;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using OpenAI.Chat;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class AgentConversation
{
    private readonly List<(ChatMessage Full, ChatMessage ForAnswer)> messages = [];
    private bool readyForAnswer;

    public AgentConversation(string question, IReadOnlyList<ConversationTurn> history, DateOnly today, AnalyticsPeriod? period)
    {
        var instructions = Prompts.System + "\n\n" + AnswerFormat.Instructions;
        instructions += FormattableString.Invariant($"\n\nТекущая дата (UTC): {today:yyyy-MM-dd}.");
        if (period is not null) instructions += "\n" + period.Instruction;
        Add(ChatMessage.CreateSystemMessage(instructions));
        foreach (var turn in history)
        {
            Add(ChatMessage.CreateUserMessage(turn.Question));
            Add(ChatMessage.CreateAssistantMessage(turn.Answer));
        }

        Add(ChatMessage.CreateUserMessage(question.Trim()));
    }

    public void BeginToolRound(AssistantChatMessage message)
    {
        Add(message);
        readyForAnswer = message.ToolCalls.Count > 0;
    }

    public void AddToolResult(ToolRunResult result)
    {
        readyForAnswer &= result is { Succeeded: true, DataSet: { Rows.Count: > 0, Truncated: false } };
        messages.Add((result.Message, result.AnswerMessage));
    }

    public ChatMessage[] GetMessages() =>
        messages.Select(item => readyForAnswer ? item.ForAnswer : item.Full).ToArray();

    private void Add(ChatMessage message) => messages.Add((message, message));
}
