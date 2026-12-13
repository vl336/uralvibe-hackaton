using System.Text.RegularExpressions;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed partial record YearRange(DateOnly Start, DateOnly End)
{
    public string Instruction =>
        $"Период уже задан с {Start:yyyy-MM-dd} по {End:yyyy-MM-dd} включительно. Используй весь диапазон, не предлагай выбрать один год.";

    public static YearRange? Resolve(string question, IReadOnlyList<ConversationTurn> history)
    {
        // Наследуем период только в цепочке уточнений. Новый год или дата отменяют прежний диапазон.
        for (var index = history.Count - 1; !Year().IsMatch(question) && index >= 0 && history[index].NeedsClarification; index--)
        {
            question = history[index].Question;
        }

        var match = Range().Match(question);
        if (!match.Success || Year().Count(question) != 2) return null;

        var first = int.Parse(match.Groups["first"].Value);
        var last = int.Parse(match.Groups["last"].Value);
        return first <= last ? new(new(first, 1, 1), new(last, 12, 31)) : null;
    }

    [GeneratedRegex(@"(?<!\d)(?:19|20)[0-9]{2}(?!\d)")]
    private static partial Regex Year();

    [GeneratedRegex(@"(?<![\d./-])(?<first>(?:19|20)[0-9]{2})(?:\s*г(?:ода?)?\.?)?\s*(?:[-‑‒–—−]|по|до)\s*(?<last>(?:19|20)[0-9]{2})(?!\d|[./-]\d)", RegexOptions.IgnoreCase)]
    private static partial Regex Range();
}
