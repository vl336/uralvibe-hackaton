using System.Text.Json;
using HrAssistant.Features.DeterministicSql.Models;
using HrAssistant.Features.DeterministicSql.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Api.Tests;

public sealed class DeterministicSqlTests
{
    private static readonly SemanticModel Model = SemanticModel.Create();
    private readonly SqlCompiler compiler = new(Model);

    [Fact]
    public void LatestHeadcountUsesTheSnapshotAndKeepsFilterValuesOutOfSql()
    {
        var request = new AnalyticalQuery(["headcount"], new(TimeMode.LatestSnapshot),
            Filters: [Filter("enterprise", "ТМК")]);
        var query = compiler.Compile(request);
        var second = compiler.Compile(request);
        Assert.Equal(query.Sql, second.Sql);
        Assert.Equal(query.Parameters.ToArray(), second.Parameters.ToArray());
        Assert.Contains("MAX(\"rep_dt\")", query.Sql);
        Assert.DoesNotContain("Тагильский", query.Sql);
        Assert.Contains(query.Parameters, parameter => Equals(parameter.Value, "Тагильский металлургический комбинат"));
        Assert.Equal(1876L, Assert.IsType<long>(Assert.Single(Assert.Single(new FixtureDatabase().Execute(query)))));
    }

    [Fact]
    public void FilterWithSqlPunctuationIsAValue()
    {
        const string name = "Учебное ООО Д'Артаньян (А; Б)";
        var query = compiler.Compile(new AnalyticalQuery(["headcount"], new(TimeMode.LatestSnapshot),
            Filters: [Filter("enterprise", name)]));
        Assert.DoesNotContain(name, query.Sql);
        Assert.Contains(query.Parameters, parameter => Equals(parameter.Value, name));
        Assert.Null(Assert.Single(Assert.Single(new FixtureDatabase().Execute(query))));
    }

    [Fact]
    public void OffSnapshotCountsActiveAssignmentsInclusivelyEvenForTheSameEmployee()
    {
        using var db = CreateFixture("""
            CREATE TABLE f_hc_month(rep_dt TEXT, ou_id INTEGER, hc INTEGER);
            INSERT INTO f_hc_month VALUES ('2025-01-31', 1, 21);
            CREATE TABLE f_assign(emp_id INTEGER, ou_id INTEGER, dt_beg TEXT, dt_end TEXT);
            INSERT INTO f_assign VALUES (7, 1, '2025-01-20', '2025-01-21'),
                (7, 1, '2025-01-21', '2025-01-25'), (8, 1, '2025-01-19', '2025-01-20');
            """);
        var offSnapshot = compiler.Compile(new AnalyticalQuery(["headcount"], new(TimeMode.OnDate, new(2025, 1, 21))));
        var onSnapshot = compiler.Compile(new AnalyticalQuery(["headcount"], new(TimeMode.OnDate, new(2025, 1, 31))));
        Assert.Equal(2L, ExecuteSingle(db, offSnapshot));
        Assert.Equal(21L, ExecuteSingle(db, onSnapshot));
    }

    [Fact]
    public void TurnoverAggregatesBothFactsBeforeJoinAndKeepsZeroDenominatorUndefined()
    {
        using var db = CreateFixture("""
            CREATE TABLE f_hc_month(rep_dt TEXT, ou_id INTEGER, hc INTEGER);
            INSERT INTO f_hc_month VALUES ('2025-01-31', 1, 40), ('2025-01-31', 1, 60),
                ('2025-02-28', 1, 200), ('2025-01-31', 2, 0), ('2025-02-28', 2, 0);
            CREATE TABLE v_org_path(ou_id INTEGER PRIMARY KEY, ou_name TEXT);
            INSERT INTO v_org_path VALUES (1, 'Цех'), (2, 'Цех');
            CREATE TABLE f_move(mv_dt TEXT, mv_type TEXT, ou_from INTEGER, ou_to INTEGER, reason_cd TEXT);
            INSERT INTO f_move VALUES ('2025-01-10', 'TERM', 1, 2, 'T01'),
                ('2025-01-20', 'TERM', 1, 2, 'T02'), ('2025-02-01', 'TERM', 1, 2, 'OTHER'),
                ('2025-02-10', 'TERM', 1, 2, 'T01'), ('2025-02-15', 'TERM', 2, 1, 'T01');
            CREATE TABLE d_term_reason(reason_cd TEXT PRIMARY KEY, is_vol INTEGER);
            INSERT INTO d_term_reason VALUES ('T01', 1), ('T02', 1), ('OTHER', 0);
            """);
        var query = compiler.Compile(new AnalyticalQuery(
            ["turnover_rate", "voluntary_termination_count", "average_monthly_headcount"],
            new(TimeMode.Period, new(2025, 1, 1), new(2025, 2, 28)),
            Dimensions: ["organization_unit"], Scope: OrganizationScope.Company));
        Assert.Contains("\"f_move\".\"ou_from\"", query.Sql);
        Assert.DoesNotContain("\"f_move\".\"ou_to\"", query.Sql);
        using var command = query.CreateCommand(db);
        using var reader = command.ExecuteReader();
        Assert.True(reader.Read());
        Assert.Equal(1, reader.GetInt64(0));
        Assert.Equal(2, reader.GetDouble(2));
        Assert.Equal(3, reader.GetInt64(3));
        Assert.Equal(150, reader.GetDouble(4));
        Assert.Equal(2, reader.GetInt64(5));
        Assert.True(reader.Read());
        Assert.Equal(2, reader.GetInt64(0));
        Assert.True(reader.IsDBNull(2));
        Assert.False(reader.Read());
    }

    [Theory]
    [InlineData("invented", null, "unsupported_metric")]
    [InlineData("headcount", "employee_email", "unsupported_dimension")]
    [InlineData("turnover_rate", "personnel_category", "incompatible_dimension")]
    public void UnsupportedMetricsAndDimensionsFailBeforeSql(string metric, string? dimension, string code)
    {
        var error = Assert.Throws<AnalyticalQueryException>(() => compiler.Compile(new AnalyticalQuery([metric],
            new(TimeMode.Period, new(2025, 1, 1), new(2025, 1, 31)),
            Dimensions: dimension is null ? [] : [dimension])));
        Assert.Equal(code, error.Code);
    }

    [Fact]
    public void PeriodRequiresCompleteCalendarMonthsAndMetricsCannotMixGrains()
    {
        var period = new QueryTime(TimeMode.Period, new(2025, 2, 2), new(2025, 1, 31));
        Assert.Equal("invalid_period", Assert.Throws<AnalyticalQueryException>(() => compiler.Compile(
            new AnalyticalQuery(["turnover_rate"], period, Scope: OrganizationScope.Company))).Code);
        Assert.Equal("incompatible_metrics", Assert.Throws<AnalyticalQueryException>(() => compiler.Compile(
            new AnalyticalQuery(["headcount", "turnover_rate"], period))).Code);
    }

    [Fact]
    public void OrganizationPathsWithoutAnEventSideAreAmbiguous()
    {
        var error = Assert.Throws<AnalyticalQueryException>(() => Model.Path("f_move", "v_org_path", null));
        Assert.Equal("ambiguous_join", error.Code);
    }

    [Theory]
    [InlineData("""{"metrics":["headcount"],"time":{"mode":"latestSnapshot"},"sql":"ignored"}""")]
    [InlineData("""{"metrics":["headcount"],"time":{"mode":0}}""")]
    [InlineData("""{"metrics":["headcount"],"time":{"mode":"latestSnapshot"},"filters":[{"dimension":"enterprise","operator":"contains","values":["a"]}]}""")]
    public void DslRejectsUnknownFieldsAndOperators(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AnalyticalQuery>(json, AnalyticalQuery.JsonOptions));

    private static QueryFilter Filter(string dimension, string value) =>
        new(dimension, FilterOperator.Eq, [JsonSerializer.SerializeToElement(value)]);

    private static SqliteConnection CreateFixture(string script)
    {
        var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = script;
        command.ExecuteNonQuery();
        return db;
    }

    private static object? ExecuteSingle(SqliteConnection connection, CompiledQuery query)
    {
        using var command = query.CreateCommand(connection);
        return command.ExecuteScalar();
    }
}
