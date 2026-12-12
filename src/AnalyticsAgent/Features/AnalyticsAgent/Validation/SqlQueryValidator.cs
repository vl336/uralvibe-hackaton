using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace HrAssistant.Features.AnalyticsAgent.Validation;

internal sealed class SqlQueryValidator(QuerySchema schema, SemanticCatalog catalog)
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
            throw new AgentException("Источник недоступен для текущей роли.", 403);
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
