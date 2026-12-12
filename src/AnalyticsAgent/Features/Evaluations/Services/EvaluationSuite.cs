using System.Text.Json;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Helpers;
using HrAssistant.Features.Evaluations.Models;

namespace HrAssistant.Features.Evaluations.Services;

internal sealed class EvaluationSuite : ITypicalQuestions
{
    private readonly ReferenceCase[] cases;
    private readonly Dictionary<string, string> idsByQuestion = new(StringComparer.Ordinal);

    public EvaluationSuite()
    {
        using var source = typeof(EvaluationSuite).Assembly.GetManifestResourceStream("typical_queries_open.json")
            ?? throw new InvalidDataException("Не найден открытый набор вопросов.");
        cases = JsonSerializer.Deserialize<ReferenceCase[]>(source, JsonSerializerOptions.Web) ?? [];
        if (cases.Length == 0)
        {
            throw new InvalidDataException("В открытом наборе нет вопросов.");
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in cases)
        {
            if (!ids.Add(item.Id) || string.IsNullOrWhiteSpace(item.Id)
                || string.IsNullOrWhiteSpace(item.Question) || !HasReference(item))
            {
                throw new InvalidDataException($"Некорректный эталон для вопроса {item.Id}.");
            }
            idsByQuestion.TryAdd(QuestionNormalizer.Normalize(item.Question), item.Id);
        }
    }

    public string? FindId(string question) => idsByQuestion.GetValueOrDefault(QuestionNormalizer.Normalize(question));

    public bool IsStandalone(string? questionId) =>
        questionId is not null && cases.Any(item => item.Id == questionId && item.RequiresData);

    private static bool HasReference(ReferenceCase item) => item.Intent switch
    {
        "clarify" or "refuse" => !string.IsNullOrWhiteSpace(item.Expected) && item.Sql is null,
        "text" or "table" or "chart" => item.Columns is { Length: > 0 } && item.Rows is { Length: > 0 }
            && item.Rows.All(row => row.Length == item.Columns.Length),
        _ => false
    };

    public IReadOnlyList<ReferenceCase> Select(IReadOnlyCollection<string> ids)
    {
        if (ids.Count == 0)
        {
            return cases;
        }

        var requested = ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var selected = cases.Where(item => requested.Contains(item.Id)).ToArray();
        if (requested.Count != selected.Length)
        {
            requested.ExceptWith(selected.Select(item => item.Id));
            throw new ArgumentException($"Нет таких вопросов в открытом наборе — {string.Join(", ", requested)}.");
        }

        return selected;
    }
}
