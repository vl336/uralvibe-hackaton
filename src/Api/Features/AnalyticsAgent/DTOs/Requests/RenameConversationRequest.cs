using System.ComponentModel.DataAnnotations;

namespace HrAssistant.Features.AnalyticsAgent.DTOs.Requests;

public sealed record RenameConversationRequest(
    [Required(ErrorMessage = "Введите название чата.")]
    [StringLength(120, ErrorMessage = "Название чата должно содержать не больше 120 символов.")]
    string Title) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Title.Contains('\0'))
        {
            yield return new ValidationResult("Название чата содержит недопустимый символ.", [nameof(Title)]);
        }
    }
}
