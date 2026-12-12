namespace HrAssistant.Data.Entities;

public sealed class ResultChart
{
    public required string Id { get; set; }

    public required string ResultId { get; set; }

    public required string DataSetId { get; set; }

    public int? Position { get; set; }

    public required string ChartSpec { get; set; }

    public required string SourceId { get; set; }

    public required string Sql { get; set; }

    public AnalyticsResult? Result { get; set; }
}
