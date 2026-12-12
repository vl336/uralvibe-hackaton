using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed class ProtectedQueryTests
{
    private static AnalyticsAccess Unit(int id, bool children = false) => new(false, [new(id, children)]);

    private static string Plan(string metric, string[]? fields = null, int? grade = null, int? top = null,
        string? start = null, string? end = null) =>
        JsonSerializer.Serialize(new
        {
            Metric = metric,
            GroupBy = fields ?? [],
            Filters = grade.HasValue ? [new { field = "grade", value = grade.ToString() }] : Array.Empty<object>(),
            StartDate = start,
            EndDate = end,
            Top = top
        });

    private static async Task<QueryDataSet> Run(AnalyticsAccess access, string plan)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddLogging();
        services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse");
        services.AddSingleton<IAnalyticsAccessProvider>(new FixedAnalyticsAccess(access));
        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var scope = container.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IAnalyticsQueryRunner>();
        return await runner.ExecuteAsync("hr-synthetic", plan, CancellationToken.None);
    }

    [Fact]
    public async Task CompanyAndManagerHaveDifferentPopulations()
    {
        var plan = Plan("headcount");
        var company = await Run(AnalyticsAccess.Company, plan);
        Assert.Equal(6354, company.Rows.Single()["headcount"].GetInt32());
        var manager = await Run(Unit(102, true), plan);
        Assert.Equal(1876, manager.Rows.Single()["headcount"].GetInt32());
        Assert.DoesNotContain("__minimum", manager.Columns);
        Assert.DoesNotContain("emp_id", manager.Columns);
        Assert.DoesNotContain("RefreshPlan", JsonSerializer.Serialize(manager));
    }

    [Fact]
    public async Task NoScopeAndNoDescendantsNeverExpandAccess()
    {
        foreach (var access in new[] { AnalyticsAccess.Denied, Unit(102), Unit(999999, true) })
        {
            var error = await Assert.ThrowsAsync<AgentException>(() => Run(access, Plan("headcount")));
            Assert.Equal(403, error.StatusCode);
        }
    }

    [Theory]
    [InlineData(105, 1, 5, 52500)]
    [InlineData(104, 8, 6, 175833)]
    public async Task SalaryUsesDistinctEmployeesAtAndAboveFive(int unit, int grade, int people, int average)
    {
        var data = await Run(Unit(unit), Plan("average_salary", grade: grade, end: "2026-11-30"));
        var row = Assert.Single(data.Rows);
        Assert.Equal(people, row["employees"].GetInt32());
        Assert.Equal(average, row["average_salary"].GetDouble());
        Assert.DoesNotContain("salary", data.Columns);
    }

    [Fact]
    public async Task SmallGroupBlocksSalaryAndHeadcountEvenOutsideTop()
    {
        foreach (var plan in new[] { Plan("average_salary", grade: 1), Plan("headcount", grade: 1),
            Plan("average_salary", ["grade"], top: 1), Plan("headcount", ["grade"], top: 1) })
        {
            var error = await Assert.ThrowsAsync<AgentException>(() => Run(Unit(112), plan));
            Assert.Equal(403, error.StatusCode);
            Assert.Contains("не менее 5", error.Message);
        }
    }

    [Theory]
    [InlineData("fio")]
    [InlineData("salary")]
    [InlineData("emp_id")]
    [InlineData("birth_dt")]
    [InlineData("email")]
    [InlineData("tab_num")]
    public async Task PersonalFieldsAreNotDimensions(string field)
    {
        var error = await Assert.ThrowsAsync<AgentException>(() => Run(AnalyticsAccess.Company,
            Plan("average_salary", [field])));
        Assert.Equal(409, error.StatusCode);
    }

    [Fact]
    public async Task RefreshChecksCurrentColumnAndMetricGrants()
    {
        var allowed = AnalyticsAccess.Company with
        {
            Grants = [new AnalyticsGrant("f_hc_month", ["hc", "rep_dt"], ["headcount"])]
        };
        var first = await Run(allowed, Plan("headcount"));
        var plan = Assert.IsType<string>(first.RefreshPlan);
        Assert.Equal(6354, first.Rows.Single()["headcount"].GetInt32());
        var limited = allowed with { Grants = [new AnalyticsGrant("f_hc_month", ["rep_dt"], ["headcount"])] };
        Assert.NotEqual(allowed.ScopeKey, limited.ScopeKey);
        Assert.Equal(403, (await Assert.ThrowsAsync<AgentException>(() => Run(limited, plan))).StatusCode);
        Assert.Equal(403, (await Assert.ThrowsAsync<AgentException>(() => Run(allowed, Plan("fte")))).StatusCode);
        Assert.Equal(409, (await Assert.ThrowsAsync<AgentException>(() => Run(allowed, "SELECT 1"))).StatusCode);
    }

    [Fact]
    public async Task TurnoverUsesScopedNumeratorAndMonthlyDenominator()
    {
        var data = await Run(Unit(239, true), Plan("turnover_rate", start: "2025-01-01", end: "2025-12-31"));
        var row = Assert.Single(data.Rows);
        Assert.Equal(8.5, row["turnover_rate"].GetDouble());
        Assert.Equal(66, row["voluntary_terminations"].GetInt32());
        Assert.Equal(772.3, row["average_headcount"].GetDouble());
    }
}

internal sealed class FixedAnalyticsAccess(AnalyticsAccess access) : IAnalyticsAccessProvider
{
    public Task<AnalyticsAccess> GetAsync(CancellationToken cancellationToken) => Task.FromResult(access);
}
