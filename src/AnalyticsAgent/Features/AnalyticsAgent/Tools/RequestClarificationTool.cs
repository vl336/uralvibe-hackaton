using System.ComponentModel;
using System.Text.RegularExpressions;
using HrAssistant.Features.AnalyticsAgent.Models;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal static partial class RequestClarificationTool
{
    public static ToolExecutionResult Execute(
        ToolExecutionContext context,
        [Description("Короткий вопрос для пользователя.")] string question,
        [Description("От 2 до 6 коротких ответов для кнопок. Если вариантов нет, передай [].")] string[]? options = null)
    {
        if (string.IsNullOrWhiteSpace(question))
            return ToolExecutionResult.Failure("Передайте непустой строковый аргумент question.");

        var prompt = Clarification.Create(question, options ?? []);
        if (context.Period is { } period && (AsksPeriod().IsMatch(prompt.Question) ||
            prompt.Options.Count > 0 && prompt.Options.All(YearChoice().IsMatch)))
        {
            return ToolExecutionResult.Failure(period.Instruction + " Вызови инструмент расчёта или уточни только недостающие условия.");
        }

        return ToolExecutionResult.Clarify(prompt);
    }

    [GeneratedRegex(@"\b(?:како[йм]|какие|выбери(?:те)?|уточни(?:те)?|укажи(?:те)?)\s+(?:год[аы]?|период|диапазон лет)\b", RegexOptions.IgnoreCase)]
    private static partial Regex AsksPeriod();

    [GeneratedRegex(@"^(?:за\s+)?(?:19|20)[0-9]{2}(?:\s*г(?:од)?\.?)?$", RegexOptions.IgnoreCase)]
    private static partial Regex YearChoice();
}
