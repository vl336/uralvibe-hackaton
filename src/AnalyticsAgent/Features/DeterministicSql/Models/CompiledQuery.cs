using Microsoft.Data.Sqlite;

namespace HrAssistant.Features.DeterministicSql.Models;

internal sealed record CompiledQuery(string Sql, IReadOnlyList<QueryParameter> Parameters)
{
    public SqliteCommand CreateCommand(SqliteConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = Sql;
        foreach (var parameter in Parameters)
        {
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        }

        return command;
    }
}

internal sealed record QueryParameter(string Name, object Value);
