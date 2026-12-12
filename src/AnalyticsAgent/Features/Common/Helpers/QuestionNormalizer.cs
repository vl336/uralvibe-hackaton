using System.Text.RegularExpressions;

namespace HrAssistant.Features.Common.Helpers;

public static partial class QuestionNormalizer
{
    // Убираем только известные цели на границе запроса. «Для отдела продаж» и даты остаются фильтрами.
    private const string Purpose =
        @"для (?:(?:подготовки|составления) )?(?:(?:годового|квартального|ежемесячного|итогового) )?" +
        @"(?:отчета|отчетности|презентации|доклада|совещания|слайда|справки|планирования|анализа|статистики)" +
        @"(?: на совещании| (?:для )?(?:руководства|руководству|совета директоров|директора|директору))?";

    public static string Normalize(string question)
    {
        var text = Spaces().Replace(question.ToLowerInvariant().Replace('ё', 'е'), " ")
            .Trim().TrimEnd('?', '!', '.', ' ');
        var normalized = PurposeAtStart().Replace(text, "");
        normalized = PurposeAtEnd().Replace(normalized, "").TrimEnd('?', '!', '.', ',', ':', ';', '—', '–', ' ');
        return normalized.Length == 0 ? text : normalized;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^(?:мне )?" + Purpose + @"(?: ?[:,—–-] ?| )")]
    private static partial Regex PurposeAtStart();

    [GeneratedRegex(@" (?:это )?(?:мне )?(?:(?:нужно|надо|требуется) )?" + Purpose + "$")]
    private static partial Regex PurposeAtEnd();
}
