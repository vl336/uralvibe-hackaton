using System.Text;
using HrAssistant.Features.AnalyticsAgent.Models;
using PgSqlParser;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class DbSchemaFormatter
{
    private const string TruncationNotice = "\n… описание схемы ограничено настройками агента.";

    public static string Format(DbSchemaSnapshot schema, int maximumCharacters)
    {
        if (maximumCharacters <= 0)
        {
            return string.Empty;
        }

        var description = new StringBuilder(Math.Min(maximumCharacters, 4_096));
        foreach (var line in Describe(schema))
        {
            if (description.Length + line.Length > maximumCharacters)
            {
                var noticeLength = Math.Min(maximumCharacters, TruncationNotice.Length);
                description.Length = Math.Min(description.Length, maximumCharacters - noticeLength);
                description.Append(TruncationNotice.AsSpan(0, noticeLength));
                break;
            }

            description.Append(line);
        }

        return description.ToString();
    }

    private static IEnumerable<string> Describe(DbSchemaSnapshot schema)
    {
        yield return "Разрешённые источники и столбцы PostgreSQL:\n";
        foreach (var (relation, columns) in schema.Relations)
        {
            yield return $"\n{PgIdentifier.Quote(relation.Schema)}.{PgIdentifier.Quote(relation.Name)}\n";

            foreach (var column in columns)
            {
                var nullability = column.IsNullable ? "допускает NULL" : "NOT NULL";
                yield return $"  - {PgIdentifier.Quote(column.Name)}: {column.DataType}, {nullability}\n";
            }
        }
    }
}
