using System.ComponentModel.DataAnnotations;

namespace HrAssistant.Features.AnalyticsAgent.DTOs.Requests;

/// <summary>Вопрос и идентификатор диалога. Без идентификатора сервер начинает новый диалог.</summary>
public sealed record StreamAnalyticsRequest(
    [Required(ErrorMessage = "Задайте вопрос для анализа.")] string Question,
    Guid? ConversationId = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ConversationId == Guid.Empty)
        {
            yield return new ValidationResult("Идентификатор диалога не может быть пустым.", [nameof(ConversationId)]);
        }

        if (Question.Contains('\0'))
        {
            yield return new ValidationResult("Вопрос содержит недопустимый символ.", [nameof(Question)]);
        }
    }
}
