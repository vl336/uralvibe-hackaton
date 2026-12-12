using EvolveDb;
using Npgsql;

namespace HrAssistant.Data;

public static class DatabaseMigrator
{
    public static void Migrate(string connectionString)
    {
        using var connection = new NpgsqlConnection(connectionString);
        var evolve = new Evolve(connection)
        {
            Schemas = ["public"],
            EmbeddedResourceAssemblies = [typeof(DatabaseMigrator).Assembly],
            IsEraseDisabled = true
        };

        evolve.Migrate();
    }
}
