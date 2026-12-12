using HrAssistant.Features.AnalyticsAgent.Exceptions;
using HrAssistant.Features.AnalyticsAgent.Models;
using PgSqlParser;

namespace HrAssistant.Features.AnalyticsAgent.Validation;

internal static class SqlQueryValidator
{
    private const int MaximumSqlLength = 10_000;

    private static readonly HashSet<string> AllowedFunctions = new(StringComparer.Ordinal)
    {
        "abs", "avg", "bool_and", "bool_or", "btrim", "ceil", "ceiling", "char_length",
        "coalesce", "concat", "count", "date_bin", "date_part", "date_trunc", "dense_rank",
        "floor", "greatest", "lag", "last_value", "lead", "least", "length", "lower",
        "max", "min", "nullif", "ntile", "position", "round", "row_number", "rank",
        "string_agg", "substring", "sum", "to_char", "to_date", "to_number", "trim", "upper"
    };

    public static string Validate(string sql, QuerySchema schema)
    {
        var normalized = Normalize(sql);
        var parsed = Parser.Parse(normalized);
        if (!parsed.IsSuccess)
        {
            throw new SqlValidationException("SQL не разобран. Проверьте синтаксис PostgreSQL SELECT.");
        }

        var tree = parsed.Value;
        ValidateStatement(tree);

        var references = tree.GetReferences();
        ValidateRelations(references.Tables, schema);
        ValidateFunctions(references.Functions);
        ValidateColumns(references.Columns, schema, FindOutputAliases(tree));

        return normalized;
    }

    private static string Normalize(string sql)
    {
        var normalized = sql.Trim();
        if (normalized.Length is 0 or > MaximumSqlLength)
        {
            throw new SqlValidationException("SQL-запрос пуст или превышает допустимую длину.");
        }

        if (normalized.IndexOfAny([';', '\\', '$', '\0']) >= 0
            || normalized.Contains("--", StringComparison.Ordinal)
            || normalized.Contains("/*", StringComparison.Ordinal)
            || normalized.Contains("*/", StringComparison.Ordinal))
        {
            throw new SqlValidationException(
                "Разрешён только один SQL-запрос без комментариев, разделителей и нестандартных строковых литералов.");
        }

        return normalized;
    }

    private static void ValidateStatement(ParseResult tree)
    {
        var statements = StatementClassifier.Classify(tree);
        if (statements.Count != 1
            || statements[0].Kind != StatementKind.Select
            || !statements[0].IsReadOnly
            || statements[0].HasDataModifyingCte
            || statements[0].HasSelectInto
            || statements[0].HasLockingClause)
        {
            throw new SqlValidationException("Разрешён один запрос SELECT без записи и блокировок.");
        }

        if (tree.Descendants<WithClause>().Any()
            || tree.Descendants<RangeFunction>().Any()
            || tree.Descendants<RangeTableFunc>().Any()
            || tree.Descendants<JsonTable>().Any()
            || tree.Descendants<RangeTableSample>().Any())
        {
            throw new SqlValidationException(
                "WITH, табличные функции и выборка TABLESAMPLE запрещены.");
        }

        if (tree.Descendants<ColumnRef>().Any(column => ContainsStar(column.Fields))
            || tree.Descendants<A_Indirection>().Any(value => ContainsStar(value.Indirection)))
        {
            throw new SqlValidationException("Перечислите нужные столбцы вместо SELECT *.");
        }

        if (tree.Descendants<A_Expr>().Any(expression => expression.Name.Count > 1)
            || tree.Descendants<SortBy>().Any(sort => sort.UseOp.Count > 1)
            || tree.Descendants<TypeName>().Any(type =>
                type.Names.Count > 1 && type.Names[0].String?.Sval != "pg_catalog"))
        {
            throw new SqlValidationException(
                "Используйте обычные операторы и встроенные типы PostgreSQL.");
        }
    }

    private static bool ContainsStar(IEnumerable<Node> nodes) =>
        nodes.Any(node => node.NodeCase == Node.NodeOneofCase.AStar);

    private static void ValidateRelations(IReadOnlyList<TableReference> tables, QuerySchema schema)
    {
        if (tables.Count == 0)
        {
            throw new SqlValidationException("Запрос должен читать хотя бы один разрешённый источник.");
        }

        foreach (var table in tables)
        {
            if (table.IsCte || table.Role != TableRole.Read || string.IsNullOrWhiteSpace(table.Schema))
            {
                throw new SqlValidationException("Для каждого источника укажите полное имя: схема.источник.");
            }

            var relation = new SchemaRelation(table.Schema, table.Name);
            if (!schema.Relations.ContainsKey(relation))
            {
                throw new SqlValidationException(
                    $"Источник {PgIdentifier.Quote(relation.Schema)}.{PgIdentifier.Quote(relation.Name)} недоступен. " +
                    "Проверьте список в get_sql_instructions и вызовите get_table_schema для каждого источника.");
            }
        }
    }

    private static void ValidateFunctions(IReadOnlyList<FunctionReference> functions)
    {
        foreach (var function in functions)
        {
            if (function.Schema is not (null or "" or "pg_catalog") || !AllowedFunctions.Contains(function.Name))
            {
                throw new SqlValidationException(
                    $"Функция {PgIdentifier.Quote(function.Name)} не разрешена для аналитики.");
            }
        }
    }

    private static void ValidateColumns(
        IReadOnlyList<ColumnReference> columns,
        QuerySchema schema,
        IReadOnlySet<ColumnRef> outputAliases)
    {
        foreach (var column in columns)
        {
            if (outputAliases.Contains(column.Node))
            {
                continue;
            }

            if (column.Table is not { IsCte: false } table || string.IsNullOrWhiteSpace(table.Schema))
            {
                throw new SqlValidationException(
                    $"Не удалось сопоставить столбец {PgIdentifier.Quote(column.Name)} со схемой. Укажите алиас источника.");
            }

            var relation = new SchemaRelation(table.Schema, table.Name);
            if (!schema.Relations.TryGetValue(relation, out var fields)
                || !fields.Contains(column.Name))
            {
                throw new SqlValidationException(
                    $"Столбец {PgIdentifier.Quote(column.Name)} отсутствует в источнике {PgIdentifier.Quote(relation.Schema)}.{PgIdentifier.Quote(relation.Name)}.");
            }
        }
    }

    private static HashSet<ColumnRef> FindOutputAliases(ParseResult tree)
    {
        var references = new HashSet<ColumnRef>(ReferenceEqualityComparer.Instance);
        foreach (var select in tree.Descendants<SelectStmt>())
        {
            var names = select.GetOutputColumns().Select(column => column.Name).ToHashSet(StringComparer.Ordinal);
            foreach (var sort in select.SortClause)
            {
                var reference = sort.SortBy?.Node?.ColumnRef;
                if (reference is { Fields.Count: 1 } && names.Contains(reference.Fields[0].String?.Sval))
                {
                    references.Add(reference);
                }
            }
        }

        return references;
    }
}
