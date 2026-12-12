using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Usage.Contracts;

namespace HrAssistant.Features.Usage.Services;

internal sealed class QuestionTopicClassifier : IQuestionTopicClassifier
{
    private static readonly (string Topic, string[] Stems)[] Categories =
    [
        ("Оплата труда", ["зарплат", "заработ", "оклад", "оплат", "выплат", "преми", "фот", "доход", "вознагражден", "зп"]),
        ("Грейды", ["грейд", "разряд", "grade"]),
        ("Текучесть и увольнения", ["текуч", "увол", "выбыт", "удержан", "отток", "ушл"]),
        ("Наём и вакансии", ["найм", "наем", "прием", "принят", "принял", "ваканси", "подбор", "нанят", "нанял"]),
        ("Рабочее время", ["переработ", "отпуск", "больничн", "отработ", "сверхуроч", "неяв", "абсент", "прогул"]),
        ("Состав персонала", ["возраст", "стаж", "пол", "женщин", "мужчин", "образован", "поколен"]),
        ("Численность персонала", ["числен", "работник", "сотрудник", "персонал", "человек", "люд", "штат", "занят", "ссч", "headcount"])
    ];

    public string Classify(string question, IReadOnlyList<ConversationTurn> history)
    {
        if (Match(question) is { } topic)
        {
            return topic;
        }

        for (var index = history.Count - 1; index >= 0; index--)
        {
            if (Match(history[index].Question) is { } previous)
            {
                return previous;
            }
        }

        return "Другое";
    }

    private static string? Match(string text)
    {
        var words = text.ToLowerInvariant().Replace('ё', 'е')
            .Split([' ', '\n', '\r', '\t', ',', '.', '!', '?', ':', ';', '(', ')', '/', '-'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var (topic, stems) in Categories)
        {
            if (words.Any(word => stems.Any(stem => stem.Length <= 3
                ? word == stem
                : word.StartsWith(stem, StringComparison.Ordinal))))
            {
                return topic;
            }
        }

        return null;
    }
}
