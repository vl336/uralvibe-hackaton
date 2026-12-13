using System.Net;
using System.Net.Http.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task HeadcountDashboard_ManagerGetsOnlyDataFromAssignedDivision()
    {
        using var client = CreateAccessClient(userAId);
        await AssignManagerScopeAsync(userAId, 101);
        var board = await client.GetFromJsonAsync<HeadcountDashboardResponse>("/api/analytics-agent/headcount");
        Assert.NotNull(board);
        Assert.Equal(3215, board.Months[^1].Count);
    }

    [Fact]
    public async Task HeadcountDashboard_ReturnsSixSnapshotsWithinTheCurrentScope()
    {
        const string url = "/api/analytics-agent/headcount";
        using var anonymous = factory.CreateClient();
        using var unauthorized = await anonymous.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        using var client = CreateAccessClient(userAId);
        var company = Assert.IsType<HeadcountDashboardResponse>(
            await client.GetFromJsonAsync<HeadcountDashboardResponse>(url));
        Assert.Equal(new DateOnly(2026, 11, 30), company.ReportDate);
        Assert.Equal(6, company.Months.Count);
        Assert.Equal(new DateOnly(2026, 6, 30), company.Months[0].Date);
        Assert.Equal(6354, company.Months[^1].Count);
        Assert.Equal(company.Months[^1].Count, company.Divisions.Sum(division => division.Count));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        db.UserRoleScopes.Add(new UserRoleScope
        {
            UserId = userAId,
            OrganizationScopes = """[{"organizationUnitId":102,"includeChildren":true}]"""
        });
        await db.SaveChangesAsync();
        var limited = Assert.IsType<HeadcountDashboardResponse>(
            await client.GetFromJsonAsync<HeadcountDashboardResponse>(url));
        Assert.Equal(1876, limited.Months[^1].Count);
        Assert.Equal(limited.Months[^1].Count, Assert.Single(limited.Divisions).Count);

        await SetAccessRoleAsync(userAId, "MEMBER");
        using var forbidden = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }
}
