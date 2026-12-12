using System.ComponentModel;
using HrAssistant.Features.AnalyticsAgent.Models;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal static class RequestClarificationTool
{
    public static ToolExecutionResult Execute(
        [Description("Короткий вопрос для пользователя.")] string question,
        [Description("От 2 до 6 коротких ответов для кнопок. Если вариантов нет, передай [].")] string[]? options = null) =>
        string.IsNullOrWhiteSpace(question)
            ? ToolExecutionResult.Failure("Передайте непустой строковый аргумент question.")
            : ToolExecutionResult.Clarify(Clarification.Create(question, options ?? []));
}
