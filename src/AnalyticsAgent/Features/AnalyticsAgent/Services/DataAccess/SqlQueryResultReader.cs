using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.AnalyticsAgent.Validation;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class SqlQueryResultReader(IOptions<DatabaseConfig> configOptions)
{
    private const string ResultName = "Результат запроса";

    private readonly DatabaseConfig config = configOptions.Value;

    public async Task<SqlQueryResult> ReadAsync(
        SqliteDataReader reader,
        string validatedSql,
        AnalyticsPlan plan,
        CancellationToken cancellationToken)
    {
        // У вакансий нет данных сотрудников, размер выборки по людям к ним неприменим.
        var requiresMinimum = plan.Metric is not ("open_vacancy_count" or "closed_vacancy_count"
            or "average_vacancy_close_days" or "closed_vacancy_source_share");
        var minimum = reader.FieldCount - 1;
        if (minimum < 1 || reader.GetName(minimum) != "__minimum")
        {
            throw new AgentException("Не удалось проверить размер групп.", 403);
        }

        var visible = plan.EmployeeList ? plan.GroupBy.Length : minimum;
        var columnCount = Math.Min(visible, config.MaxColumns);
        var columns = GetUniqueColumnNames(reader, columnCount);
        if (plan.EmployeeList && !columns.SequenceEqual(plan.GroupBy))
        {
            return SqlQueryResult.Failure("Не удалось вывести выбранные поля списка. Выберите меньше столбцов.");
        }

        var headcount = plan.EmployeeList ? reader.GetOrdinal("headcount") : -1;
        var rows = new List<IReadOnlyDictionary<string, JsonElement>>(config.MaxRows);
        var truncated = columnCount < visible;
        var emptyResult = new QueryDataSet(
            ResultName, columns, [], false, $"ds_{Guid.NewGuid():N}", config.SourceId, validatedSql, new HashSet<string>());
        var characters = JsonSerializer.Serialize(new { dataSetId = emptyResult.DataSetId, data = emptyResult }).Length;
        if (characters > config.MaxQueryResultCharacters)
        {
            return SqlQueryResult.Failure(
                "Описание результата превышает допустимый размер. Выберите меньше столбцов или укоротите их имена.");
        }

        while (await reader.ReadAsync(cancellationToken))
        {
            if (requiresMinimum && (reader.IsDBNull(minimum) || reader.GetInt64(minimum) < AnalyticsPlanValidator.MinimumEmployees))
            {
                throw new AgentException(AnalyticsPlanValidator.SmallGroup, 403);
            }

            if (rows.Count == config.MaxRows)
            {
                truncated = true;
                break;
            }

            var (row, cellsTruncated) = ReadRow(reader, columns);
            // Список разворачиваем только из проверенных групп, без идентификаторов и порядка сотрудников.
            int? employees = plan.EmployeeList ? reader.GetInt32(headcount) : null;
            truncated |= cellsTruncated;
            if (!TryAppendRows(rows, row, employees, ref characters))
            {
                if (rows.Count == 0)
                {
                    return SqlQueryResult.Failure(
                        "Результат не помещается в лимит ответа. Выберите меньше столбцов или более короткие значения.");
                }

                truncated = true;
                break;
            }
        }

        if (requiresMinimum && rows.Count == 0)
        {
            throw new AgentException(AnalyticsPlanValidator.SmallGroup, 403);
        }

        return SqlQueryResult.Success(emptyResult with
        {
            Rows = rows,
            Truncated = truncated,
            NumericColumns = columns.Where(column => IsNumeric(rows, column)).ToHashSet(StringComparer.Ordinal)
        });
    }

    private bool TryAppendRows(List<IReadOnlyDictionary<string, JsonElement>> rows,
        IReadOnlyDictionary<string, JsonElement> row, int? employees, ref int characters)
    {
        var copies = employees ?? 1;
        var rowLength = JsonSerializer.Serialize(row).Length + 1;
        var firstComma = rows.Count == 0 ? 1 : 0;
        var available = (config.MaxQueryResultCharacters - characters + firstComma) / rowLength;
        var count = Math.Min(copies, Math.Min(config.MaxRows - rows.Count, available));
        if (count == 0 || employees.HasValue && count < AnalyticsPlanValidator.MinimumEmployees) return false;

        rows.AddRange(Enumerable.Repeat(row, count));
        characters += count * rowLength - firstComma;
        return count == copies;
    }

    private static bool IsNumeric(IEnumerable<IReadOnlyDictionary<string, JsonElement>> rows, string column)
    {
        var kinds = rows.Select(row => row[column].ValueKind);
        return kinds.Any(kind => kind == JsonValueKind.Number)
            && kinds.All(kind => kind is JsonValueKind.Number or JsonValueKind.Null);
    }

    private (IReadOnlyDictionary<string, JsonElement> Row, bool Truncated) ReadRow(
        SqliteDataReader reader,
        IReadOnlyList<string> columns)
    {
        var row = new Dictionary<string, JsonElement>(columns.Count, StringComparer.Ordinal);
        var truncated = false;
        for (var index = 0; index < columns.Count; index++)
        {
            var (value, cellTruncated) = ToJsonValue(reader.GetValue(index), config.MaxCellCharacters);
            row.Add(columns[index], value);
            truncated |= cellTruncated;
        }

        return (row, truncated);
    }

    private static string[] GetUniqueColumnNames(SqliteDataReader reader, int columnCount)
    {
        var assigned = new HashSet<string>(StringComparer.Ordinal);
        var columns = new string[columnCount];
        for (var index = 0; index < columnCount; index++)
        {
            var name = reader.GetName(index);
            var candidate = name;
            for (var suffix = 2; !assigned.Add(candidate); suffix++)
            {
                candidate = $"{name}_{suffix}";
            }

            columns[index] = candidate;
        }

        return columns;
    }

    private static (JsonElement Value, bool Truncated) ToJsonValue(object? value, int maximumCharacters)
    {
        switch (value)
        {
            case null or DBNull:
                return (JsonSerializer.SerializeToElement<object?>(null), false);
            case byte[]:
                return (JsonSerializer.SerializeToElement("[двоичное значение пропущено]"), true);
            case string text:
                return LimitText(text, maximumCharacters);
        }

        JsonElement element;
        try
        {
            element = JsonSerializer.SerializeToElement(value, value.GetType());
        }
        catch (Exception exception) when (exception is NotSupportedException or ArgumentException)
        {
            return LimitText(Convert.ToString(value) ?? string.Empty, maximumCharacters);
        }

        return element.GetRawText().Length <= maximumCharacters
            ? (element, false)
            : (JsonSerializer.SerializeToElement("[значение превышает допустимый размер]"), true);
    }

    private static (JsonElement Value, bool Truncated) LimitText(string value, int maximumCharacters)
    {
        if (value.Length <= maximumCharacters)
        {
            return (JsonSerializer.SerializeToElement(value), false);
        }

        var length = maximumCharacters - 1;
        if (length > 0 && char.IsHighSurrogate(value[length - 1]))
        {
            length--;
        }

        return (JsonSerializer.SerializeToElement(value[..length] + "…"), true);
    }
}
