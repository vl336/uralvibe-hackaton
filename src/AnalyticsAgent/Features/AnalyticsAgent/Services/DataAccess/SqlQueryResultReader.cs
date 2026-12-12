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
        CancellationToken cancellationToken)
    {
        var columnCount = Math.Min(reader.FieldCount - 1, config.MaxColumns);
        var columns = GetUniqueColumnNames(reader, columnCount);
        var rows = new List<IReadOnlyDictionary<string, JsonElement>>(config.MaxRows);
        var truncated = columnCount < reader.FieldCount - 1;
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
            var minimum = reader.FieldCount - 1;
            if (reader.IsDBNull(minimum) || reader.GetInt64(minimum) < AnalyticsPlanValidator.MinimumEmployees)
            {
                throw new AgentException(AnalyticsPlanValidator.SmallGroup, 403);
            }

            if (rows.Count == config.MaxRows)
            {
                truncated = true;
                break;
            }

            var (row, cellsTruncated) = ReadRow(reader, columns);
            var rowCharacters = JsonSerializer.Serialize(row).Length + (rows.Count == 0 ? 0 : 1);
            if (characters + rowCharacters > config.MaxQueryResultCharacters)
            {
                if (rows.Count == 0)
                {
                    return SqlQueryResult.Failure(
                        "Строка результата слишком большая. Выберите меньше столбцов или более короткие значения.");
                }

                truncated = true;
                break;
            }

            rows.Add(row);
            characters += rowCharacters;
            truncated |= cellsTruncated;
        }

        if (rows.Count == 0)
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
