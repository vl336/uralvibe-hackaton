using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed partial class QueryParameters(SqliteCommand command)
{
    public string Bind(string value)
    {
        var name = $"$p{command.Parameters.Count}";
        command.Parameters.AddWithValue(name, value);
        return name;
    }

    // Только для отображения выполненного запроса. Для чтения всегда используются параметры.
    public string DisplaySql() => Placeholder().Replace(command.CommandText, match =>
        "'" + Convert.ToString(command.Parameters[match.Value].Value)?.Replace("'", "''") + "'");

    [GeneratedRegex(@"\$p[0-9]+")]
    private static partial Regex Placeholder();
}
