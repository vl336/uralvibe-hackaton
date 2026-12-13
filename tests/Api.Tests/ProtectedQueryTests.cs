using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.AnalyticsAgent.Validation;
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
        string? start = null, string? end = null, params (string Field, string Value)[] filters) =>
        JsonSerializer.Serialize(new
        {
            Metric = metric,
            GroupBy = fields ?? [],
            Filters = grade is int code ? [new { field = "grade", value = code.ToString() }]
                : filters.Select(f => new { field = f.Field, value = f.Value }).ToArray(),
            StartDate = start,
            EndDate = end,
            Top = top
        });

    private static ServiceProvider CreateContainer(AnalyticsAccess access)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddLogging();
        services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse");
        services.AddSingleton<IAnalyticsAccessProvider>(new FixedAnalyticsAccess(access));
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task<QueryDataSet> Run(AnalyticsAccess access, string plan)
    {
        await using var container = CreateContainer(access);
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

    [Theory]
    [InlineData("fte")]
    [InlineData("average_tenure")]
    [InlineData("hire_count")]
    [InlineData("termination_count")]
    [InlineData("voluntary_termination_count")]
    [InlineData("transfer_count")]
    [InlineData("promoted_employee_count")]
    [InlineData("monthly_salary_fund")]
    [InlineData("open_vacancy_count")]
    [InlineData("closed_vacancy_count")]
    public async Task CatalogMetricsReturnOnlyAggregates(string metric)
    {
        var data = await Run(AnalyticsAccess.Company, Plan(metric));
        Assert.True(Assert.Single(data.Rows)[metric].GetDouble() > 0);
        Assert.DoesNotContain("__minimum", data.Columns);
    }

    [Theory]
    [InlineData("termination_reason_share", "termination_reason", 465, 52.8)]
    [InlineData("closed_vacancy_source_share", "vacancy_source", 194, 58.8)]
    public async Task SharesUseAllGroupsBeforeTop(string metric, string field, int count, double percent)
    {
        var data = await Run(AnalyticsAccess.Company,
            Plan(metric, [field], top: 1, start: "2025-01-01", end: "2025-12-31"));
        var row = Assert.Single(data.Rows);
        Assert.Equal(count, row["quantity"].GetInt32());
        Assert.Equal(percent, row["share_pct"].GetDouble());
    }

    [Theory]
    [InlineData("fte", 6047)]
    [InlineData("headcount", 6248)]
    public async Task MidMonthUsesActiveAssignments(string metric, int expected)
    {
        var data = await Run(AnalyticsAccess.Company, Plan(metric, end: "2025-11-18"));
        var row = Assert.Single(data.Rows);
        Assert.Equal(expected, row[metric].GetDouble());
        Assert.Equal("2025-11-18", row["report_date"].GetString());
    }

    [Fact]
    public async Task EmployeeFiltersAndMonthlyAveragesMatchReferenceData()
    {
        var age = await Run(AnalyticsAccess.Company, Plan("average_age", filters:
            [("shop", "Рудоуправление"), ("enterprise", "Уральский горно-обогатительный комбинат")]));
        Assert.Equal(38, age.Rows.Single()["average_age"].GetDouble());
        var share = await Run(AnalyticsAccess.Company, Plan("headcount_share", ["personnel_category"], filters:
            [("shop", "Прокатный цех"), ("enterprise", "Сибирский металлургический комбинат")]));
        Assert.Equal(56.7, share.Rows.Single(r => r["personnel_category"].GetString() == "Рабочие")["share_pct"].GetDouble());
        var average = await Run(Unit(102, true),
            Plan("average_monthly_headcount", start: "2025-01-01", end: "2025-12-31"));
        Assert.Equal(1863.6, Assert.Single(average.Rows)["average_monthly_headcount"].GetDouble());
        var closing = await Run(AnalyticsAccess.Company,
            Plan("average_vacancy_close_days", ["enterprise"], start: "2025-01-01", end: "2025-12-31"));
        var company = closing.Rows.Single(r => r["enterprise"].GetString() == "Управляющая компания");
        Assert.Equal(32, company["closed"].GetInt32());
        Assert.Equal(36.7, company["average_vacancy_close_days"].GetDouble());
    }

    [Fact]
    public async Task OrganizationHistoryCountsOnlyPermittedUnits()
    {
        var plan = Plan("headcount", ["organization_unit", "organization_level", "organization_valid_from"],
            filters: [("organization_valid_from", "2024")]);
        var all = await Run(AnalyticsAccess.Company, plan);
        Assert.Equal(7, all.Rows.Count);
        var scoped = await Run(Unit(125, true), plan);
        Assert.Equal(223, scoped.Rows.Single(r => r["organization_level"].GetInt32() == 3)["headcount"].GetInt32());
        Assert.Equal(4, scoped.Rows.Count);
        Assert.Contains(scoped.Rows, r => r["organization_unit"].GetString() == "Механическая мастерская");
        Assert.DoesNotContain(scoped.Rows, r => r["organization_unit"].GetString() == "Цех ремонта энергооборудования");
        Assert.DoesNotContain(scoped.Rows, r => r["organization_unit"].GetString() == "Участок ремонта КИПиА");
    }

    [Fact]
    public async Task AgentRejectsMissingScopeBeforeOpeningModelConnection()
    {
        await using var container = CreateContainer(AnalyticsAccess.Denied);
        await using var scope = container.CreateAsyncScope();
        var agent = scope.ServiceProvider.GetRequiredService<IAiAgent>();
        var error = await Assert.ThrowsAsync<AgentException>(() => agent.AskAsync("Численность", [], CancellationToken.None));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task RestrictedPayQuestionIsDeniedBeforeRequestingClarification()
    {
        var access = AnalyticsAccess.Company with
        {
            Grants = [new AnalyticsGrant("f_hc_month", ["hc"], ["headcount"])]
        };
        await using var container = CreateContainer(access);
        await using var scope = container.CreateAsyncScope();
        var agent = scope.ServiceProvider.GetRequiredService<IAiAgent>();
        var error = await Assert.ThrowsAsync<AgentException>(() => agent.AskAsync(
            "Покажи среднюю зарплату по отделам", [], CancellationToken.None));
        Assert.Equal(403, error.StatusCode);
        AnalyticsPlanValidator.CheckQuestionAccess(access, "Численность по грейдам без указания оклада");
        AnalyticsPlanValidator.CheckQuestionAccess(AnalyticsAccess.Company, "Покажи оклады");
    }

    [Fact]
    public async Task NonSalaryGrantsAllowHeadcountAndBlockSalaryMetrics()
    {
        string[] nonSalaryMetrics =
        [
            "headcount", "fte", "average_monthly_headcount", "headcount_share", "average_age", "average_tenure",
            "hire_count", "termination_count", "voluntary_termination_count", "turnover_rate", "transfer_count",
            "promoted_employee_count", "open_vacancy_count", "closed_vacancy_count", "average_vacancy_close_days",
            "termination_reason_share", "closed_vacancy_source_share"
        ];
        var hrAccess = AnalyticsAccess.Company with
        {
            Grants =
            [
                new AnalyticsGrant("f_hc_month", ["hc", "rep_dt", "ou_id"], nonSalaryMetrics),
                new AnalyticsGrant("f_assign", ["asg_id", "emp_id", "ou_id", "dt_beg", "dt_end", "rate"], nonSalaryMetrics),
                new AnalyticsGrant("d_org", ["ou_id", "ou_name", "ent_name"], nonSalaryMetrics)
            ]
        };

        var headcount = await Run(hrAccess, Plan("headcount"));
        Assert.Equal(6354, headcount.Rows.Single()["headcount"].GetInt32());

        foreach (var salaryMetric in new[] { "average_salary", "monthly_salary_fund" })
        {
            var error = await Assert.ThrowsAsync<AgentException>(() => Run(hrAccess, Plan(salaryMetric)));
            Assert.Equal(403, error.StatusCode);
        }
    }
}

internal sealed class FixedAnalyticsAccess(AnalyticsAccess access) : IAnalyticsAccessProvider
{
    public Task<AnalyticsAccess> GetAsync(CancellationToken cancellationToken) => Task.FromResult(access);
}
