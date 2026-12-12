using System.Globalization;
using HrAssistant.Features.DeterministicSql.Models;
using HrAssistant.Features.DeterministicSql.Validation;

namespace HrAssistant.Features.DeterministicSql.Services;

internal sealed class SqliteQueryBuilder(SemanticModel model, ValidatedQuery plan)
{
    private readonly List<QueryParameter> parameters = [];
    private readonly List<string> ctes = [];
    private QueryTime Time => plan.Request.Time;

    public CompiledQuery Compile()
    {
        var body = plan.Metrics[0].Strategy == MetricStrategy.SnapshotOrAssignment
            ? Headcount(plan.Metrics[0]) : Period();
        var ordering = (plan.Request.OrderBy ?? []).Select(item =>
            $"{Quote(item.Field)} {(item.Direction == SortDirection.Desc ? "DESC" : "ASC")} NULLS LAST").ToList();
        if (Time.Mode == TimeMode.Monthly) ordering.Add("report_date ASC");
        ordering.AddRange(plan.Dimensions.Select(dimension => $"{Quote(Key(dimension))} ASC"));
        var order = ordering.Count == 0 ? "" : $"\nORDER BY {string.Join(", ", ordering)}";
        var with = ctes.Count == 0 ? "" : $"WITH {string.Join(",\n", ctes)}\n";
        var limit = Bind(plan.Request.Limit ?? 500);
        return new CompiledQuery($"{with}{body}{order}\nLIMIT {limit}", parameters.ToArray());
    }

    private string Headcount(MetricDefinition metric)
    {
        var quantity = metric.SnapshotValue!;
        var snapshot = quantity.Entity;
        var date = model.TemporalColumn(snapshot, "snapshot_date");
        var quantityExpression = Reference(quantity);
        if (Time.Mode == TimeMode.Monthly)
        {
            var (from, to) = Range();
            return Fact(snapshot, $"{Reference(date)} AS report_date, SUM({quantityExpression}) AS headcount",
                [Between(date, from, to)], [date], extraColumns: [quantity]);
        }

        if (Time.Mode == TimeMode.LatestSnapshot)
        {
            var latest = $"(SELECT MAX({Quote(date.Name)}) FROM {Table(snapshot)})";
            return Fact(snapshot, $"SUM({quantityExpression}) AS headcount",
                [$"{Reference(date)} = {latest}"], [], extraColumns: [quantity]);
        }

        var asOf = Bind(Date(Time.From!.Value));
        var assignment = metric.AssignmentEntity!;
        var start = model.TemporalColumn(assignment, "start");
        var end = model.TemporalColumn(assignment, "end_inclusive");
        var snapshotExists = $"EXISTS (SELECT 1 FROM {Table(snapshot)} WHERE {Quote(date.Name)} = {asOf})";
        var weightedSnapshots = Fact(snapshot, $"{quantityExpression} AS weight", [$"{Reference(date)} = {asOf}"],
            [], aggregate: false, extraColumns: [quantity]);
        var activeAssignments = Fact(assignment, "1 AS weight",
            [$"{Reference(start)} <= {asOf}", $"{Reference(end)} >= {asOf}", $"NOT {snapshotExists}"], [], aggregate: false);

        ctes.Add($"population AS (\n{weightedSnapshots}\nUNION ALL\n{activeAssignments}\n)");
        var total = plan.Dimensions.Length == 0
            ? $"CASE WHEN {snapshotExists} THEN SUM(weight) ELSE COUNT(*) END"
            : "SUM(weight)";
        var columns = OutputColumns();
        var group = columns.Length == 0 ? "" : $"\nGROUP BY {string.Join(", ", columns)}";
        return $"SELECT {Prefix(columns)}{total} AS headcount FROM population{group}";
    }

    private string Period()
    {
        var (from, to) = Range();
        var average = plan.Dependencies.SingleOrDefault(metric => metric.Strategy == MetricStrategy.AverageSnapshots);
        var events = plan.Dependencies.SingleOrDefault(metric => metric.Strategy == MetricStrategy.CountEvents);
        var keys = plan.Dimensions.Select(dimension => Quote(Key(dimension))).ToArray();
        var columns = OutputColumns();
        var parts = new List<string>();
        if (average is not null)
        {
            var value = average.SnapshotValue!;
            var date = model.TemporalColumn(value.Entity, "snapshot_date");
            var monthly = Fact(value.Entity, $"SUM({Reference(value)}) AS monthly_headcount",
                [Between(date, from, to)], [date], extraColumns: [value]);
            var group = columns.Length == 0 ? "" : $" GROUP BY {string.Join(", ", columns)}";
            ctes.Add($"monthly AS (\n{monthly}\n)");
            ctes.Add($"average_snapshot AS (SELECT {Prefix(columns)}AVG(monthly_headcount) AS value, COUNT(*) AS snapshot_months FROM monthly{group})");
            parts.Add("average_snapshot");
        }

        if (events is not null)
        {
            var entity = events.EventEntity!;
            var date = model.TemporalColumn(entity, "event_date");
            var predicates = events.Filters.Select(filter => $"{Reference(filter.Column)} = {Bind(filter.Value)}")
                .Prepend(Between(date, from, to)).ToArray();
            var counts = Fact(entity, "COUNT(*) AS value", predicates, [], events.EventOrganization,
                extraColumns: events.Filters.Select(filter => filter.Column).ToArray());
            ctes.Add($"voluntary_events AS (\n{counts}\n)");
            parts.Add("voluntary_events");
        }

        var select = new List<string>();
        foreach (var dimension in plan.Dimensions)
        {
            var key = Quote(Key(dimension));
            var label = Quote(dimension.Id);
            var labels = parts.Select(part => $"{part}.{label}").ToArray();
            select.Add($"scope_keys.{key} AS {key}");
            select.Add($"{(labels.Length == 1 ? labels[0] : $"COALESCE({string.Join(", ", labels)})")} AS {label}");
        }

        select.AddRange(plan.Metrics.Select(metric => $"{PeriodValue(metric)} AS {Quote(metric.Id)}"));
        if (average is not null) select.Add("COALESCE(average_snapshot.snapshot_months, 0) AS snapshot_months");
        if (keys.Length == 0)
        {
            return $"SELECT {string.Join(", ", select)}\nFROM {string.Join(" CROSS JOIN ", parts)}";
        }

        var keyProjection = string.Join(", ", keys);
        ctes.Add($"scope_keys AS ({string.Join(" UNION ", parts.Select(part => $"SELECT {keyProjection} FROM {part}"))})");
        var joins = parts.Select(part => $"LEFT JOIN {part} ON {string.Join(" AND ",
            keys.Select(key => $"scope_keys.{key} IS {part}.{key}"))}");
        return $"SELECT {string.Join(", ", select)}\nFROM scope_keys\n{string.Join("\n", joins)}";
    }

    private string PeriodValue(MetricDefinition metric) => metric.Strategy switch
    {
        MetricStrategy.AverageSnapshots => "average_snapshot.value",
        MetricStrategy.CountEvents => "COALESCE(voluntary_events.value, 0)",
        MetricStrategy.Ratio =>
            $"CASE WHEN average_snapshot.snapshot_months = {Bind(AnalyticalQueryValidator.Months(Time.From!.Value, Time.To!.Value))} "
            + $"THEN {Bind(metric.Ratio!.Scale)} * COALESCE(voluntary_events.value, 0) / NULLIF(average_snapshot.value, 0) END",
        _ => throw new InvalidDataException("Неподдерживаемая стратегия метрики периода.")
    };

    private string Fact(string root, string value, IEnumerable<string> conditions, ColumnRef[] timeGroups,
        ColumnRef? organizationSide = null, bool aggregate = true, ColumnRef[]? extraColumns = null)
    {
        var grouped = plan.Dimensions.SelectMany(dimension => new[] { dimension.Key, dimension.Label }).Concat(timeGroups).ToArray();
        var targets = grouped.Concat(plan.Filters.Select(filter => filter.Column)).Concat(extraColumns ?? [])
            .Select(column => column.Entity).Distinct(StringComparer.Ordinal);
        var orderedJoins = new Dictionary<string, JoinDefinition>(StringComparer.Ordinal);
        foreach (var target in targets)
        {
            foreach (var edge in model.Path(root, target, organizationSide))
            {
                if (orderedJoins.TryGetValue(edge.To.Entity, out var previous) && previous != edge)
                    throw new AnalyticalQueryException("ambiguous_join", $"К {edge.To.Entity} ведут разные связи.");
                orderedJoins.TryAdd(edge.To.Entity, edge);
            }
        }

        var joins = orderedJoins.Values.Select(edge => $"LEFT JOIN {Table(edge.To.Entity)} ON {Reference(edge.From)} = {Reference(edge.To)}");
        var projections = plan.Dimensions.SelectMany(dimension => new[]
        {
            $"{Reference(dimension.Key)} AS {Quote(Key(dimension))}",
            $"{Reference(dimension.Label)} AS {Quote(dimension.Id)}"
        });
        var where = conditions.Concat(plan.Filters.Select(Predicate));
        var group = !aggregate || grouped.Length == 0 ? "" : $"\nGROUP BY {string.Join(", ", grouped.Select(Reference))}";
        return $"SELECT {Prefix(projections)}{value}\nFROM {Table(root)}\n{string.Join("\n", joins)}\nWHERE {string.Join(" AND ", where)}{group}";
    }

    private string Predicate(ValidatedFilter filter)
    {
        var names = filter.Values.Select(Bind).ToArray();
        var column = Reference(filter.Column);
        return names.Length == 1 ? $"{column} = {names[0]}" : $"{column} IN ({string.Join(", ", names)})";
    }

    private (string From, string To) Range() => (Bind(Date(Time.From!.Value)), Bind(Date(Time.To!.Value)));
    private string Between(ColumnRef column, string from, string to) => $"{Reference(column)} BETWEEN {from} AND {to}";
    private string[] OutputColumns() => plan.Dimensions.SelectMany(dimension => new[] { Quote(Key(dimension)), Quote(dimension.Id) }).ToArray();
    private string Table(string entity) => Quote(model.PhysicalName(entity));
    private string Reference(ColumnRef column) => $"{Table(column.Entity)}.{Quote(column.Name)}";
    private string Bind(object value)
    {
        var name = $"$p{parameters.Count}";
        parameters.Add(new QueryParameter(name, value));
        return name;
    }

    private static string Key(DimensionDefinition dimension) => $"{dimension.Id}_id";
    private static string Date(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string Quote(string identifier) => $"\"{identifier.Replace("\"", "\"\"")}\"";
    private static string Prefix(IEnumerable<string> columns) => string.Concat(columns.Select(column => $"{column}, "));
}
