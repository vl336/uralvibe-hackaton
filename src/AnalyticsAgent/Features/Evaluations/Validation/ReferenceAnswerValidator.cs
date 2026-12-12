using System.Globalization;
using System.Text.Json;

namespace HrAssistant.Features.Evaluations.Validation;

internal static class ReferenceAnswerValidator
{
    public static string? FindMismatch(string[] columns, JsonElement[][] expected, string[][] observed)
    {
        var invalidRow = Array.FindIndex(observed, row => row is null || row.Length != columns.Length);
        if (invalidRow >= 0)
        {
            return $"В строке {invalidRow + 1} ожидалось полей — {columns.Length}, " +
                $"судья извлёк {observed[invalidRow]?.Length ?? 0}.";
        }

        var candidates = new int[expected.Length][];
        var assigned = new int[observed.Length];
        Array.Fill(assigned, -1);
        for (var row = 0; row < expected.Length; row++)
        {
            var matches = Enumerable.Range(0, observed.Length).ToArray();
            for (var column = 0; column < columns.Length; column++)
            {
                var matching = matches.Where(index =>
                    Matches(columns[column], expected[row][column], observed[index][column])).ToArray();
                if (matching.Length == 0)
                {
                    return expected.Length == observed.Length
                        ? DescribeMismatch(columns, expected[row], observed, matches, column)
                        : $"{CountError()} Нет совпадения для строки «{string.Join(" | ", expected[row])}».";
                }

                matches = matching;
            }

            candidates[row] = matches;
            if (!TryAssign(row, candidates, assigned, new bool[observed.Length]))
            {
                return $"Не хватает отдельной строки ответа для «{string.Join(" | ", expected[row])}».";
            }
        }

        var extra = Array.IndexOf(assigned, -1);
        return extra < 0 ? null : $"{CountError()} Лишняя строка «{string.Join(" | ", observed[extra])}».";

        string CountError() => $"Ожидалось строк — {expected.Length}, получено — {observed.Length}.";
    }

    private static string DescribeMismatch(
        string[] columns, JsonElement[] expected, string[][] observed, int[] candidates, int column)
    {
        var sameOtherFields = candidates.Where(index =>
            Enumerable.Range(column + 1, columns.Length - column - 1)
                .All(i => Matches(columns[i], expected[i], observed[index][i]))).ToArray();
        var rows = sameOtherFields.Length > 0 ? sameOtherFields : candidates;
        var actual = rows.Select(index => observed[index][column]).Distinct();
        return $"Эталонная строка «{string.Join(" | ", expected)}», поле «{columns[column]}». " +
            $"Ожидалось «{expected[column]}», судья извлёк «{string.Join("», «", actual)}».";
    }

    // Если допуски пересекаются, уже выбранной строке можно подобрать другое соответствие.
    private static bool TryAssign(int row, int[][] candidates, int[] assigned, bool[] visited)
    {
        foreach (var index in candidates[row])
        {
            if (visited[index])
            {
                continue;
            }

            visited[index] = true;
            if (assigned[index] < 0 || TryAssign(assigned[index], candidates, assigned, visited))
            {
                assigned[index] = row;
                return true;
            }
        }

        return false;
    }

    private static bool Matches(string column, JsonElement expected, string observed)
    {
        if (string.IsNullOrWhiteSpace(observed))
        {
            return false;
        }

        if (expected.ValueKind == JsonValueKind.String && expected.GetString() is { } text)
        {
            return string.Equals(Normalize(text), Normalize(observed), StringComparison.OrdinalIgnoreCase);
        }

        if (expected.ValueKind != JsonValueKind.Number || !expected.TryGetDecimal(out var value)
            || !decimal.TryParse(observed.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var actual))
        {
            return false;
        }

        var tolerance = column switch
        {
            "avg_age" => 0.2m,
            _ when column.EndsWith("_pct", StringComparison.Ordinal) => 0.3m,
            _ when column.StartsWith("avg_", StringComparison.Ordinal) => Math.Abs(value) * 0.01m,
            _ => 0m
        };
        return actual >= value - tolerance && actual <= value + tolerance;
    }

    private static string Normalize(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
