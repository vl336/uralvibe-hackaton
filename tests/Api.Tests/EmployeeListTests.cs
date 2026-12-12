using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class TypicalAnalyticsTests
{
    private static object EmployeeList(string[] fields, object[]? filters = null, string? asOf = null) =>
        new { fields, filters = filters ?? [], as_of = asOf };

    [Fact]
    public async Task EmployeeListWithoutFieldsOffersChoicesBeforeReadingData()
    {
        var result = await AskToolAsync("get_employee_list", EmployeeList([]));
        Assert.True(result.NeedsClarification);
        Assert.InRange(result.ClarificationOptions.Count, 2, 6);
        Assert.Empty(result.ExecutedSql);
        Assert.Empty(result.DataSets);
    }

    [Fact]
    public async Task EmployeeListOnlyReturnsRequestedColumnsInManagersScope()
    {
        var access = new AnalyticsAccess(false, [new(102, true)]);
        string[] fields = ["personnel_category", "enterprise"];
        var result = await AskToolAsync("get_employee_list", EmployeeList(fields), access);
        var data = Assert.Single(result.DataSets);
        Assert.Equal(fields, data.Columns);
        Assert.True(data.Truncated);
        Assert.InRange(data.Rows.Count, 5, 100);
        Assert.All(data.Rows, row =>
        {
            Assert.Equal(fields, row.Keys);
            Assert.Equal("Тагильский металлургический комбинат", row["enterprise"].GetString());
        });
        Assert.Contains("| ---", result.Answer);
        Assert.Single(result.ExecutedSql);
    }

    [Fact]
    public async Task EmployeeListShowsEmploymentLabelsAndFiltersByCode()
    {
        var args = EmployeeList(["employment_type"], Filters(("EmploymentType", "OSN"), ("Enterprise", "ТМК")));
        var result = await AskToolAsync("get_employee_list", args);
        Assert.Contains("Основное место работы", result.Answer);
        Assert.Contains("Показана часть списка", result.Answer);
        Assert.All(Assert.Single(result.DataSets).Rows, row =>
            Assert.Equal("Основное место работы", row["employment_type"].GetString()));
    }

    [Fact]
    public async Task EmployeeListTruncationKeepsAtLeastFiveRowsPerVisibleCombination()
    {
        // При простом LIMIT 100 последняя комбинация в демобазе представлена одной строкой.
        var result = await AskToolAsync("get_employee_list", EmployeeList(["shop", "personnel_category"]));
        var data = Assert.Single(result.DataSets);
        Assert.True(data.Truncated);
        Assert.InRange(data.Rows.Count, 5, 100);
        var groups = data.Rows.GroupBy(row => (row["shop"].GetString(), row["personnel_category"].GetString()));
        Assert.All(groups, group => Assert.True(group.Count() >= 5));
    }

    [Fact]
    public async Task EmployeeListAllowsExactlyFiveAndRechecksScopeOnRefresh()
    {
        var args = EmployeeList(["grade"], Filters(("Grade", "1")), "2026-11-30");
        var access = new AnalyticsAccess(false, [new(105, false)]);
        var result = await AskToolAsync("get_employee_list", args, access);
        var data = Assert.Single(result.DataSets);
        Assert.False(data.Truncated);
        Assert.Equal(5, data.Rows.Count);
        Assert.All(data.Rows, row => Assert.Equal("1", row["grade"].ToString()));

        var plan = Assert.IsType<string>(data.RefreshPlan);
        var refreshed = await RefreshListAsync(access, data.SourceId, plan);
        Assert.Equal(data.Columns, refreshed.Columns);
        Assert.Equal(5, refreshed.Rows.Count);

        var smaller = new AnalyticsAccess(false, [new(112, false)]);
        var error = await Assert.ThrowsAsync<AgentException>(() => RefreshListAsync(smaller, data.SourceId, plan));
        Assert.Equal(403, error.StatusCode);
        Assert.Contains("не менее 5", error.Message);
    }

    [Fact]
    public async Task EmployeeListRejectsSmallGroupsBeyondVisibleRows()
    {
        var error = await Assert.ThrowsAsync<AgentException>(() =>
            AskToolAsync("get_employee_list", EmployeeList(["enterprise", "position"])));
        Assert.Equal(403, error.StatusCode);
        Assert.Contains("не менее 5", error.Message);
    }

    [Fact]
    public async Task EmployeeListRefreshEnforcesColumnGrantsAndAllowedFields()
    {
        var result = await AskToolAsync("get_employee_list", EmployeeList(["grade"]));
        var data = Assert.Single(result.DataSets);
        var json = Assert.IsType<string>(data.RefreshPlan);
        var restricted = AnalyticsAccess.Company with
        {
            Grants =
            [
                new("f_assign", ["emp_id", "ou_id", "dt_beg", "dt_end"], ["headcount"]),
                new("f_hc_month", ["rep_dt"], ["headcount"])
            ]
        };
        var error = await Assert.ThrowsAsync<AgentException>(() => RefreshListAsync(restricted, data.SourceId, json));
        Assert.Equal(403, error.StatusCode);

        var plan = Assert.IsType<AnalyticsPlan>(JsonSerializer.Deserialize<AnalyticsPlan>(json));
        foreach (var field in new[] { "fio", "email", "emp_id", "tab_num", "salary", "birth_dt", "education" })
        {
            var invalid = JsonSerializer.Serialize(plan with { GroupBy = [field] });
            await Assert.ThrowsAsync<AgentException>(() =>
                RefreshListAsync(AnalyticsAccess.Company, data.SourceId, invalid));
        }

        var sensitiveFilter = JsonSerializer.Serialize(plan with { Filters = [new("age_above", "35")] });
        await Assert.ThrowsAsync<AgentException>(() =>
            RefreshListAsync(AnalyticsAccess.Company, data.SourceId, sensitiveFilter));
    }

    private static async Task<QueryDataSet> RefreshListAsync(AnalyticsAccess access, string sourceId, string plan)
    {
        using var provider = Container(new ToolChoice(null, new { }), access);
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAnalyticsQueryRunner>().ExecuteAsync(sourceId, plan, default);
    }
}
