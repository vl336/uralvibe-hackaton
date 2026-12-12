using HrAssistant.Features.Common.Contracts;
using OpenAI.Chat;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record ToolExecutionResult(
    object? Payload,
    QueryDataSet? DataSet = null,
    Clarification? Clarification = null,
    bool Succeeded = true,
    object? AnswerPayload = null,
    string? DirectAnswer = null)
{
    public static ToolExecutionResult Failure(string message) =>
        new(new { error = message }, Succeeded: false);

    public static ToolExecutionResult Clarify(Clarification prompt) =>
        new(new { question = prompt.Question, options = prompt.Options }, Clarification: prompt);
}

internal sealed record ToolRunResult(
    ToolChatMessage Message,
    ToolChatMessage AnswerMessage,
    QueryDataSet? DataSet,
    Clarification? Clarification,
    bool Succeeded,
    string? DirectAnswer);
