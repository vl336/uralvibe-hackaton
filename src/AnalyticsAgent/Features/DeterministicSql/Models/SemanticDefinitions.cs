namespace HrAssistant.Features.DeterministicSql.Models;

internal enum MetricStrategy { SnapshotOrAssignment, AverageSnapshots, CountEvents, Ratio }

internal sealed record ColumnRef(string Entity, string Name);
internal sealed record DimensionDefinition(string Id, ColumnRef Key, ColumnRef Label, bool IsOrganization);
internal sealed record JoinDefinition(string Id, ColumnRef From, ColumnRef To);
internal sealed record MetricFilter(ColumnRef Column, object Value);
internal sealed record RatioDefinition(string Numerator, string Denominator, double Scale);

internal sealed record MetricDefinition(
    string Id,
    MetricStrategy Strategy,
    IReadOnlySet<string> Dimensions,
    string[] Dependencies,
    ColumnRef? SnapshotValue,
    string? AssignmentEntity,
    string? EventEntity,
    MetricFilter[] Filters,
    ColumnRef? EventOrganization,
    RatioDefinition? Ratio);

internal sealed record ValidatedFilter(ColumnRef Column, object[] Values);

internal sealed record ValidatedQuery(
    AnalyticalQuery Request,
    MetricDefinition[] Metrics,
    MetricDefinition[] Dependencies,
    DimensionDefinition[] Dimensions,
    ValidatedFilter[] Filters);
