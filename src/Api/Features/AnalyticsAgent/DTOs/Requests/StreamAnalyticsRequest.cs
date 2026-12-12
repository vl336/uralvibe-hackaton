using System.ComponentModel.DataAnnotations;

namespace HrAssistant.Features.AnalyticsAgent.DTOs.Requests;

public sealed record StreamAnalyticsRequest(
    [Required(ErrorMessage = "Задайте вопрос для анализа.")] string Question,
    IReadOnlyList<ConversationTurnRequest>? History = null,
    string? ConversationId = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (History is null)
        {
            yield break;
        }

        for (var index = 0; index < History.Count; index++)
        {
            if (History[index] is null)
            {
                yield return new ValidationResult(
                    "Укажите реплику пользователя и ответ агента.",
                    [$"history[{index}]"]);
            }
        }
    }
}

public sealed record ConversationTurnRequest(
    [Required(ErrorMessage = "Укажите реплику пользователя.")] string Question,
    [Required(ErrorMessage = "Укажите ответ агента.")] string Answer);
