using System.Diagnostics;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using SQLitePCL;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class ConnectionFactory(IOptions<DatabaseConfig> configOptions) : IAnalyticsDataVersion
{
    private readonly DatabaseConfig config = configOptions.Value;
    private static readonly string DatabasePath = Path.Combine(AppContext.BaseDirectory, "Data", "hr_synthetic.sqlite");
    private static readonly string ConnectionString = new SqliteConnectionStringBuilder
    {
        DataSource = DatabasePath,
        Mode = SqliteOpenMode.ReadOnly,
        Pooling = false
    }.ToString();

    string? IAnalyticsDataVersion.Current
    {
        get
        {
            var file = new FileInfo(DatabasePath);
            return file.Exists ? $"{config.SourceId}:{file.Length}:{file.LastWriteTimeUtc.Ticks}" : null;
        }
    }

    public SqliteConnection Open(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateConfig();
        var connection = new SqliteConnection(ConnectionString) { DefaultTimeout = config.CommandTimeoutSeconds };
        try
        {
            connection.Open();
            using var setup = connection.CreateCommand();
            setup.CommandText = "PRAGMA query_only=ON; PRAGMA trusted_schema=OFF;";
            setup.ExecuteNonQuery();
            ConfigureLimits(connection, cancellationToken);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private void ConfigureLimits(SqliteConnection connection, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var timeout = TimeSpan.FromMilliseconds(config.StatementTimeoutMilliseconds);
        raw.sqlite3_limit(connection.Handle, raw.SQLITE_LIMIT_LENGTH, 1_000_000);
        raw.sqlite3_limit(connection.Handle, raw.SQLITE_LIMIT_ATTACHED, 0);
        raw.sqlite3_limit(connection.Handle, raw.SQLITE_LIMIT_VARIABLE_NUMBER, 64);
        raw.sqlite3_progress_handler(connection.Handle, 1_000,
            _ => cancellationToken.IsCancellationRequested || Stopwatch.GetElapsedTime(started) >= timeout ? 1 : 0, null);
    }

    private void ValidateConfig()
    {
        if (string.IsNullOrWhiteSpace(config.SourceId))
        {
            throw new AgentException("Не указан идентификатор источника аналитики.");
        }

        if (config.MaxRows is < 1 or > 1_000
            || config.MaxColumns is < 1 or > 200
            || config.MaxCellCharacters is < 1 or > 10_000
            || config.MaxQueryResultCharacters is < 1_000 or > 200_000
            || config.CommandTimeoutSeconds is < 1 or > 120
            || config.StatementTimeoutMilliseconds is < 100 or > 120_000)
        {
            throw new AgentException("Настройки аналитической базы SQLite выходят за допустимые диапазоны.");
        }
    }
}
