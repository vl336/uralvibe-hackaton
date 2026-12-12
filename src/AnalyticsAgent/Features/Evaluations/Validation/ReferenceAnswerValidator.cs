using System.Globalization;
using System.Text.Json;

namespace HrAssistant.Features.Evaluations.Validation;

internal static class ReferenceAnswerValidator
{
    public static string? FindMismatch(string[] columns, JsonElement[][] expected, string[][] observed)
    {
        if (expected.Length != observed.Length)
        {
            return $"Ожидалось {expected.Length} строк, получено {observed.Length}.";
        }

        if (expected.Any(row => row is null || row.Length != columns.Length)
            || observed.Any(row => row is null || row.Length != columns.Length))
        {
            return $"В каждой строке должно быть {columns.Length} полей.";
        }

        var candidates = new int[expected.Length][];
        var assigned = new int[observed.Length];
        Array.Fill(assigned, -1);
        for (var row = 0; row < expected.Length; row++)
        {
            var matches = Enumerable.Range(0, observed.Length).ToList();
            for (var column = 0; column < columns.Length; column++)
            {
                matches.RemoveAll(index => !Matches(columns[column], expected[row][column], observed[index][column]));
                if (matches.Count == 0)
                {
                    return $"В эталонной строке {row + 1} не совпало поле «{columns[column]}».";
                }
            }

            candidates[row] = matches.ToArray();
            if (!TryAssign(row, candidates, assigned, new bool[observed.Length]))
            {
                return $"Для эталонной строки {row + 1} не хватает отдельной строки ответа.";
            }
        }

        return null;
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
