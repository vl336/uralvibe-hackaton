namespace HrAssistant.Features.AnalyticsAgent.Configs;

public sealed class DatabaseConfig
{
    public string SourceId { get; set; } = "hr";

    public string DatabaseConnectionString { get; set; } = string.Empty;

    public string[] AllowedSchemas { get; set; } = [];

    public bool ViewsOnly { get; set; } = true;

    public int MaxRows { get; set; } = 100;

    public int MaxColumns { get; set; } = 40;

    public int MaxCellCharacters { get; set; } = 1_000;

    public int MaxQueryResultCharacters { get; set; } = 50_000;

    public int CommandTimeoutSeconds { get; set; } = 15;

    public int StatementTimeoutMilliseconds { get; set; } = 10_000;
}
