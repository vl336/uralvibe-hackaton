using HrAssistant.Features.Common.Contracts;
using OpenAI.Chat;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record ToolExecutionResult(
    object? Payload,
    QueryDataSet? DataSet = null,
    string? Clarification = null,
    bool Succeeded = true,
    object? AnswerPayload = null,
    string? DirectAnswer = null)
{
    public static ToolExecutionResult Failure(string message) =>
        new(new { error = message }, Succeeded: false);
}

internal sealed record ToolRunResult(
    ToolChatMessage Message,
    ToolChatMessage AnswerMessage,
    QueryDataSet? DataSet,
    string? Clarification,
    bool Succeeded,
    string? DirectAnswer);
