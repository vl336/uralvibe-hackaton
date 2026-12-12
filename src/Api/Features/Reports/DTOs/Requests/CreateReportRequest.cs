using System.ComponentModel.DataAnnotations;

namespace HrAssistant.Features.Reports.DTOs.Requests;

/// <summary>Название нового отчёта. При наличии результата название можно получить из него.</summary>
public sealed record CreateReportRequest(string? Title = null, string? ResultId = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ResultId is not null && string.IsNullOrWhiteSpace(ResultId))
        {
            yield return new ValidationResult("Укажите идентификатор результата.", [nameof(ResultId)]);
        }

        if (ResultId is null && string.IsNullOrWhiteSpace(Title))
        {
            yield return new ValidationResult("Укажите название отчёта.", [nameof(Title)]);
        }
    }
}
