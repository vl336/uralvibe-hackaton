using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.DTOs.Responses;
using HrAssistant.Features.Reports.DTOs.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task AnalyticsAccess_PreservesHistoricalDepartmentButDisallowsNewAssignments()
    {
        await AssignManagerScopeAsync(userAId, 123);
        using var owner = CreateAccessClient(userAId);
        var profile = await owner.GetFromJsonAsync<CurrentUserResponse>("/api/users/me");
        Assert.NotNull(profile);
        Assert.Contains("analytics.execute", profile.Permissions);

        await SetAccessRoleAsync(userBId, "ADMIN");
        using var admin = CreateAccessClient(userBId);
        using var response = await admin.PutAsJsonAsync($"/api/admin/users/{userAId}/roles", new
        {
            roleCode = "MANAGER",
            allOrganizations = false,
            organizationScopes = new[] { new { organizationUnitId = 123, includeChildren = true } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnalyticsAccess_DoesNotGrantAnalyticsForLegacyUnknownDepartment()
    {
        using var client = CreateAccessClient(userAId);
        await AssignManagerScopeAsync(userAId, 1);
        var profile = await client.GetFromJsonAsync<CurrentUserResponse>("/api/users/me");
        Assert.NotNull(profile);
        Assert.Equal("MANAGER", profile.Role);
        Assert.DoesNotContain("analytics.execute", profile.Permissions);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/analytics-agent/headcount")).StatusCode);
    }

    [Fact]
    public async Task AnalyticsAccess_UsesCurrentRoleAndScopeWithoutNewLogin()
    {
        using var client = CreateAccessClient(userAId);
        var hr = await client.GetFromJsonAsync<CurrentUserResponse>("/api/users/me");
        Assert.NotNull(hr);
        Assert.Equal("HR", hr.Role);
        Assert.True(hr.AllOrganizations);
        Assert.Empty(hr.OrganizationScopes);
        Assert.Equal(["analytics.execute", "reports.share"], hr.Permissions);
        using var allowed = await client.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        await SetAccessRoleAsync(userBId, "ADMIN");
        using var admin = CreateAccessClient(userBId);
        using var assignment = await admin.PutAsJsonAsync($"/api/admin/users/{userAId}/roles", new
        {
            roleCode = "MANAGER",
            allOrganizations = false,
            organizationScopes = new[]
            {
                new { organizationUnitId = 101, includeChildren = true },
                new { organizationUnitId = 104, includeChildren = false }
            }
        });
        Assert.Equal(HttpStatusCode.NoContent, assignment.StatusCode);

        var manager = await client.GetFromJsonAsync<CurrentUserResponse>("/api/users/me");
        Assert.NotNull(manager);
        Assert.Equal("MANAGER", manager.Role);
        Assert.False(manager.AllOrganizations);
        Assert.Equal(["analytics.execute"], manager.Permissions);
        Assert.Equal([new OrganizationScopeResponse(101, true), new OrganizationScopeResponse(104, false)],
            manager.OrganizationScopes);
        using var managerResponse = await client.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.OK, managerResponse.StatusCode);

        using var revoked = await admin.PutAsJsonAsync("/api/admin/roles/MANAGER/permissions",
            new { permissions = Array.Empty<string>(), dataGrants = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        using var denied = await client.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var updated = await client.GetFromJsonAsync<CurrentUserResponse>("/api/users/me");
        Assert.NotNull(updated);
        Assert.Empty(updated.Permissions);
        Assert.Empty(updated.OrganizationScopes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Admin_CanUseCompanyAnalyticsAndManageRoles(bool allOrganizations)
    {
        await SetAccessRoleAsync(userBId, "ADMIN");
        using var owner = CreateAccessClient(userBId);
        using var assignment = await owner.PutAsJsonAsync($"/api/admin/users/{userAId}/roles", new
        {
            roleCode = "ADMIN",
            allOrganizations,
            organizationScopes = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.NoContent, assignment.StatusCode);

        using var admin = CreateAccessClient(userAId);
        var profile = await admin.GetFromJsonAsync<CurrentUserResponse>("/api/users/me");
        Assert.NotNull(profile);
        Assert.True(profile.AllOrganizations);
        Assert.Empty(profile.OrganizationScopes);
        Assert.Equal(["access.roles.manage", "analytics.execute"], profile.Permissions);
        Assert.False(profile.CanViewUsage);

        using var roles = await admin.GetAsync("/api/admin/roles");
        Assert.Equal(HttpStatusCode.OK, roles.StatusCode);
        var result = await CompleteChartAsync(admin);
        var executedSql = result.GetProperty("executedSql").EnumerateArray()
            .Select(sql => Assert.IsType<string>(sql.GetString())).ToArray();
        Assert.NotEmpty(executedSql);
        Assert.All(executedSql, sql => Assert.StartsWith("SELECT", sql));
        var conversationId = result.GetProperty("conversationId").GetGuid();
        var history = await admin.GetFromJsonAsync<ConversationResponse>($"/api/analytics-agent/conversations/{conversationId}");
        Assert.NotNull(history);
        Assert.Equal(executedSql, history.Items[^1].ExecutedSql);
        var reportId = result.GetProperty("reportId").GetString();
        var report = await admin.GetFromJsonAsync<ReportResponse>($"/api/reports/{reportId}");
        Assert.NotNull(report);
        Assert.NotNull(report.Capabilities);
        Assert.True(report.Capabilities.CanViewSql);
        Assert.NotNull(report.CurrentSnapshot);
        Assert.Contains(report.CurrentSnapshot.ExecutedSql, executedSql);
    }

    [Fact]
    public async Task Admin_CanToggleAnalyticsWithoutLosingRoleManagement()
    {
        await SetAccessRoleAsync(userAId, "ADMIN");
        using var admin = CreateAccessClient(userAId);
        const string endpoint = "/api/admin/roles/ADMIN/permissions";
        using var revoked = await admin.PutAsJsonAsync(endpoint,
            new { permissions = new[] { "access.roles.manage" }, dataGrants = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        using var denied = await admin.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        using var restored = await admin.PutAsJsonAsync(endpoint,
            new { permissions = new[] { "analytics.execute", "access.roles.manage" }, dataGrants = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.NoContent, restored.StatusCode);
        using var history = await admin.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
    }

    [Theory]
    [InlineData("MANAGER")]
    [InlineData("MEMBER")]
    public async Task AnalyticsAccess_RejectsRolesWithoutDataScope(string role)
    {
        await SetAccessRoleAsync(userAId, role);
        using var client = CreateAccessClient(userAId);

        using var chat = await client.PostAsJsonAsync("/api/analytics-agent/chat", new { question = "Численность" });
        Assert.Equal(HttpStatusCode.Forbidden, chat.StatusCode);
        var problem = await chat.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("Доступ к аналитике закрыт", problem?.Title);
        using var history = await client.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.Forbidden, history.StatusCode);
        using var report = await client.GetAsync("/api/reports/rpt_private");
        Assert.Equal(HttpStatusCode.Forbidden, report.StatusCode);
    }

    [Fact]
    public async Task AnalyticsAccess_RejectsCompanyWideManagerAssignmentAndLegacyScope()
    {
        await SetAccessRoleAsync(userAId, "ADMIN");
        using var admin = CreateAccessClient(userAId);
        using var response = await admin.PutAsJsonAsync($"/api/admin/users/{userBId}/roles", new
        {
            roleCode = " manager ",
            allOrganizations = true,
            organizationScopes = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var user = await db.UserAccounts.SingleAsync(account => account.Id == userBId);
        Assert.Equal("HR", user.Role);
        user.Role = "MANAGER";
        db.UserRoleScopes.Add(new UserRoleScope { UserId = userBId, AllOrganizations = true });
        await db.SaveChangesAsync();

        using var manager = CreateAccessClient(userBId);
        using var history = await manager.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.Forbidden, history.StatusCode);
    }

    [Fact]
    public async Task AnalyticsAccess_IncludesGrantedSourcesAndRejectsUnreadableGrants()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var role = await db.AccessRoles.SingleAsync(item => item.Code == "HR");
        role.DataGrants = """
            [{"sourceKey":"f_hc_month","operation":"read","allowedColumns":["hc","rep_dt"],"allowedMetrics":["headcount"]}]
            """;
        await db.SaveChangesAsync();

        using var client = CreateAccessClient(userAId);
        var answer = await PostChatAndReadCompletedAsync(client, new { question = "Численность" });
        var id = answer.GetProperty("conversationId").GetGuid();
        var saved = await db.Conversations.SingleAsync(conversation => conversation.Id == id);
        var expected = AnalyticsAccess.Company with
        {
            Grants = [new AnalyticsGrant("f_hc_month", ["hc", "rep_dt"], ["headcount"])]
        };
        Assert.Equal(expected.ScopeKey, saved.AccessScope);

        role.DataGrants = """[{"operation":"read"}]""";
        await db.SaveChangesAsync();
        using var unreadable = await client.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.Forbidden, unreadable.StatusCode);
    }

    [Fact]
    public async Task AnalyticsAccess_HonorsExplicitHrScopeAndAccountDeactivation()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        db.UserRoleScopes.Add(new UserRoleScope
        {
            UserId = userAId,
            OrganizationScopes = """[{"organizationUnitId":110,"includeChildren":true}]"""
        });
        await db.SaveChangesAsync();
        using var client = CreateAccessClient(userAId);
        var hr = await client.GetFromJsonAsync<CurrentUserResponse>("/api/users/me");
        Assert.NotNull(hr);
        Assert.False(hr.AllOrganizations);
        Assert.Equal(new OrganizationScopeResponse(110, true), Assert.Single(hr.OrganizationScopes));

        var user = await db.UserAccounts.SingleAsync(account => account.Id == userAId);
        user.Status = "blocked";
        await db.SaveChangesAsync();
        using var history = await client.GetAsync("/api/analytics-agent/conversations");
        Assert.Equal(HttpStatusCode.Unauthorized, history.StatusCode);
    }

    private HttpClient CreateAccessClient(Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userId));
        return client;
    }

    private async Task SetAccessRoleAsync(Guid userId, string role)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var user = await db.UserAccounts.SingleAsync(account => account.Id == userId);
        user.Role = role;
        await db.SaveChangesAsync();
    }
}
