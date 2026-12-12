using System.ComponentModel;
using HrAssistant.Features.AnalyticsAgent.Models;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal static class RequestClarificationTool
{
    public static ToolExecutionResult Execute([Description("Короткий вопрос для пользователя.")] string question) =>
        string.IsNullOrWhiteSpace(question)
            ? ToolExecutionResult.Failure("Передайте непустой строковый аргумент question.")
            : new ToolExecutionResult(null, Clarification: question.Trim());
}
