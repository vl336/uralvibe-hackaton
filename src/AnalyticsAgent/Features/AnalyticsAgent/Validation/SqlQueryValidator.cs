using System.Text.RegularExpressions;
using HrAssistant.Features.AnalyticsAgent.Exceptions;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace HrAssistant.Features.AnalyticsAgent.Validation;

internal sealed partial class SqlQueryValidator(QuerySchema schema, SemanticCatalog catalog)
{
    private static readonly HashSet<string> AllowedFunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "abs", "avg", "ceil", "ceiling", "coalesce", "concat", "count", "date", "datetime",
        "dense_rank", "first_value", "floor", "group_concat", "ifnull", "iif", "instr", "julianday",
        "lag", "last_value", "lead", "length", "like", "lower", "ltrim", "max", "min", "nullif",
        "ntile", "rank", "replace", "round", "row_number", "rtrim", "strftime", "string_agg",
        "substr", "substring", "sum", "time", "total", "trim", "unixepoch", "upper"
    };

    private readonly HashSet<string> expandedSources = [];
    private bool hasSource;

    [GeneratedRegex(@"\bselect\s+(?:(?:distinct|all)\s+)?\*|[.,]\s*\*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WildcardProjection();

    public static string Normalize(string sql)
    {
        var normalized = sql.Trim();
        if (normalized.Length is 0 or > 10_000)
        {
            throw new SqlValidationException("SQL-запрос пуст или превышает допустимую длину.");
        }

        if (normalized.IndexOfAny([';', '\0']) >= 0
            || normalized.Contains("--", StringComparison.Ordinal)
            || normalized.Contains("/*", StringComparison.Ordinal))
        {
            throw new SqlValidationException("Разрешён один SELECT без комментариев и точки с запятой.");
        }

        if (WildcardProjection().IsMatch(normalized))
        {
            throw new SqlValidationException("Перечислите нужные столбцы вместо SELECT *.");
        }

        return normalized;
    }

    public void Validate(SqliteCommand command)
    {
        var handle = command.Connection?.Handle ?? throw new AgentException("Нет подключения к аналитической базе.");
        if (raw.sqlite3_set_authorizer(handle, Authorize, null) != raw.SQLITE_OK)
        {
            throw new AgentException("Не удалось ограничить доступ к аналитической базе.");
        }

        command.Prepare();
        if (!hasSource)
        {
            throw new SqlValidationException("Запрос должен читать хотя бы один разрешённый источник.");
        }
    }

    private int Authorize(object? state, int action, string? table, string? column, string? database, string? source)
    {
        var allowed = action switch
        {
            raw.SQLITE_SELECT => true,
            raw.SQLITE_FUNCTION => column is not null && AllowedFunctions.Contains(column),
            raw.SQLITE_READ when table is not null && column is not null => CanRead(table, column, database, source),
            _ => false
        };
        return allowed ? raw.SQLITE_OK : raw.SQLITE_DENY;
    }

    private bool CanRead(string table, string column, string? database, string? source)
    {
        if (database is not (null or "main") || table == "d_emp" && column is "fio" or "tab_num" or "email")
        {
            return false;
        }

        // При раскрытии представления SQLite сначала читает исходные столбцы, затем считает строки без имени столбца.
        if (source is not null && schema.Contains(source) && catalog.IsViewSource(source, table))
        {
            expandedSources.Add(table);
            hasSource = true;
            return true;
        }

        if (column.Length == 0 && expandedSources.Contains(table))
        {
            return true;
        }

        var allowed = schema.Allows(table, column);
        hasSource |= allowed;
        return allowed;
    }
}
