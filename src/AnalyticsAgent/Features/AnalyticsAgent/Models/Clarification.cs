namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record Clarification(string Question, IReadOnlyList<string> Options)
{
    public const int MaxOptions = 6;

    public static Clarification Create(string question, IEnumerable<string?> options) =>
        new(question.Trim(), options
            .Select(option => option?.Trim())
            .OfType<string>()
            .Where(option => option.Length is > 0 and <= 120 && !option.Any(char.IsControl))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxOptions)
            .ToArray());
}
