using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task InternalRefreshPlan_StaysOutOfSnapshotsAndAgentResponses()
    {
        const string plan = """{"metric":"internal_plan"}""";
        factory.FakeAgent.RefreshPlan = plan;
        using var owner = CreateAccessClient(userAId);
        var result = await CompleteChartAsync(owner);
        var reportId = result.GetProperty("reportId").GetString();
        var resultId = result.GetProperty("resultId").GetString();
        var sql = result.GetProperty("executedSql")[1].GetString();
        Assert.StartsWith("SELECT", sql);
        Assert.DoesNotContain("internal_plan", result.GetRawText());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        Assert.Equal(plan, (await db.ReportTemplates.SingleAsync(t => t.ReportId == reportId)).Sql);
        Assert.Equal(plan, (await db.ResultCharts.SingleAsync(c => c.ResultId == resultId)).Sql);
        Assert.Equal(sql, (await db.ReportSnapshots.SingleAsync(s => s.ReportId == reportId)).Sql);

        var history = await owner.GetStringAsync(
            $"/api/analytics-agent/conversations/{result.GetProperty("conversationId").GetGuid()}");
        Assert.DoesNotContain("internal_plan", history);
        var report = await owner.GetFromJsonAsync<ReportResponse>($"/api/reports/{reportId}");
        Assert.Equal(sql, report?.ExecutedSql);
        Assert.Equal(sql, report?.CurrentSnapshot?.ExecutedSql);
    }

    [Fact]
    public async Task ChangedOrganization_HidesPriorChatAndBlocksReuseOfItsResult()
    {
        await AssignManagerScopeAsync(userAId, 101);
        using var owner = CreateAccessClient(userAId);
        var result = await CompleteChartAsync(owner);
        var conversationId = result.GetProperty("conversationId").GetGuid();
        var resultId = result.GetProperty("resultId").GetString();
        const string history = "/api/analytics-agent/conversations";
        var before = await owner.GetFromJsonAsync<ConversationSummaryResponse[]>(history);
        Assert.NotNull(before);
        Assert.Equal(conversationId, Assert.Single(before).ConversationId);

        await AssignManagerScopeAsync(userAId, 102);

        var after = await owner.GetFromJsonAsync<ConversationSummaryResponse[]>(history);
        Assert.NotNull(after);
        Assert.Empty(after);
        using var oldChat = await owner.GetAsync($"{history}/{conversationId}");
        Assert.Equal(HttpStatusCode.NotFound, oldChat.StatusCode);
        using var continuation = await owner.PostAsJsonAsync("/api/analytics-agent/chat",
            new { conversationId, question = "Сравни с прошлым годом" });
        Assert.Equal(HttpStatusCode.NotFound, continuation.StatusCode);
        using var reuse = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        Assert.Equal(HttpStatusCode.NotFound, reuse.StatusCode);

        var current = await PostChatAndReadCompletedAsync(owner, new { question = "Сколько сотрудников?" });
        Assert.NotEqual(conversationId, current.GetProperty("conversationId").GetGuid());
        Assert.Empty(factory.FakeAgent.LastHistory);
    }

    [Fact]
    public async Task NarrowerScope_BlocksSavedReportAndPanelOperationsBeforeExecution()
    {
        using var owner = CreateAccessClient(userAId);
        var result = await CompleteChartAsync(owner);
        var report = $"/api/reports/{result.GetProperty("reportId").GetString()}";
        var chart = ChartReference(result);
        using var added = await owner.PostAsJsonAsync($"{report}/panels", chart);
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var panel = await added.Content.ReadFromJsonAsync<PanelResponse>();
        Assert.NotNull(panel);
        var refresh = $"{report}/panels/{panel.Id}/refresh";
        using var allowed = await owner.PostAsync(refresh, null);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        var calls = factory.FakeQueryRunner.CallCount;

        await AssignManagerScopeAsync(userAId, 101);

        foreach (var suffix in new[] { "", "/snapshots", "/access" })
        {
            using var read = await owner.GetAsync(report + suffix);
            Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        }

        using var edit = await owner.PatchAsJsonAsync(report, new UpdateReportRequest(Title: "Отчёт"));
        Assert.Equal(HttpStatusCode.Forbidden, edit.StatusCode);
        using var snapshot = await owner.PostAsync($"{report}/refresh", null);
        Assert.Equal(HttpStatusCode.Forbidden, snapshot.StatusCode);
        using var panelRefresh = await owner.PostAsync(refresh, null);
        Assert.Equal(HttpStatusCode.NotFound, panelRefresh.StatusCode);
        Assert.Equal(calls, factory.FakeQueryRunner.CallCount);

        var current = await CompleteChartAsync(owner);
        using var oldReport = await owner.PostAsJsonAsync($"{report}/panels", ChartReference(current));
        Assert.Equal(HttpStatusCode.NotFound, oldReport.StatusCode);
        using var oldChart = await owner.PostAsJsonAsync(
            $"/api/reports/{current.GetProperty("reportId").GetString()}/panels", chart);
        Assert.Equal(HttpStatusCode.NotFound, oldChart.StatusCode);
    }

    [Fact]
    public async Task ReducedDataGrants_InvalidateThePriorReportAndChatForTheSameRole()
    {
        using var owner = CreateAccessClient(userAId);
        var result = await CompleteChartAsync(owner);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var role = await db.AccessRoles.SingleAsync(r => r.Code == "HR");
        role.DataGrants =
            """[{"sourceKey":"f_hc_month","operation":"read","allowedColumns":["hc"],"allowedMetrics":["headcount"]}]""";
        await db.SaveChangesAsync();

        using var report = await owner.GetAsync($"/api/reports/{result.GetProperty("reportId").GetString()}");
        Assert.Equal(HttpStatusCode.Forbidden, report.StatusCode);
        using var oldChat = await owner.GetAsync(
            $"/api/analytics-agent/conversations/{result.GetProperty("conversationId").GetGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, oldChat.StatusCode);
    }

    [Fact]
    public async Task SharedReport_RequiresCurrentScopeEvenWithAnExistingGrant()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var result = await CompleteChartAsync(owner);
        var report = $"/api/reports/{result.GetProperty("reportId").GetString()}";
        using var grant = await owner.PostAsJsonAsync($"{report}/access", new GrantReportAccessRequest(userBId.ToString()));
        Assert.Equal(HttpStatusCode.OK, grant.StatusCode);
        using var initial = await viewer.GetAsync(report);
        Assert.Equal(HttpStatusCode.OK, initial.StatusCode);

        await AssignManagerScopeAsync(userBId, 101);
        using var read = await viewer.GetAsync(report);
        using var snapshots = await viewer.GetAsync($"{report}/snapshots");
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, snapshots.StatusCode);
    }

    [Fact]
    public async Task Manager_SeesAggregatesWithoutSqlOrSharePermission()
    {
        await AssignManagerScopeAsync(userAId, 101);
        using var client = CreateAccessClient(userAId);
        var result = await CompleteChartAsync(client);
        Assert.Equal(0, result.GetProperty("executedSql").GetArrayLength());
        var reportId = result.GetProperty("reportId").GetString();
        var history = await client.GetFromJsonAsync<ConversationResponse>(
            $"/api/analytics-agent/conversations/{result.GetProperty("conversationId").GetGuid()}");
        Assert.NotNull(history);
        Assert.Equal(reportId, history.Items.Last().ReportId);
        Assert.All(history.Items, item => Assert.Empty(item.ExecutedSql));

        var reportPath = $"/api/reports/{reportId}";
        var report = await client.GetFromJsonAsync<ReportResponse>(reportPath);
        Assert.NotNull(report);
        Assert.False(report.Capabilities?.CanShare);
        Assert.False(report.Capabilities?.CanViewSql);
        Assert.Null(report.ExecutedSql);
        Assert.NotNull(report.CurrentSnapshot);
        Assert.NotEmpty(report.CurrentSnapshot.Rows);
        Assert.Null(report.CurrentSnapshot.ExecutedSql);

        using var refreshed = await client.PostAsync($"{reportPath}/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var snapshot = await refreshed.Content.ReadFromJsonAsync<ReportSnapshotDto>();
        Assert.NotNull(snapshot);
        Assert.Null(snapshot.ExecutedSql);
        var versions = await client.GetFromJsonAsync<ReportSnapshotDto[]>($"{reportPath}/snapshots");
        Assert.NotNull(versions);
        Assert.Equal(2, versions.Length);
        Assert.All(versions, version => Assert.Null(version.ExecutedSql));
        using var grant = await client.PostAsJsonAsync(
            $"{reportPath}/access", new GrantReportAccessRequest(userBId.ToString()));
        Assert.Equal(HttpStatusCode.Forbidden, grant.StatusCode);
    }

    private static async Task<JsonElement> CompleteChartAsync(HttpClient client)
    {
        var initial = await PostChatAndReadCompletedAsync(client, new { question = "Численность по месяцам" });
        return await PostChatAndReadCompletedAsync(client, new
        {
            conversationId = initial.GetProperty("conversationId").GetGuid(),
            question = "За 2025 год"
        });
    }

    private static AddPanelRequest ChartReference(JsonElement result)
    {
        var resultId = result.GetProperty("resultId").GetString();
        var chartId = result.GetProperty("charts")[0].GetProperty("id").GetString();
        Assert.NotNull(resultId);
        Assert.NotNull(chartId);
        return new AddPanelRequest(resultId, chartId);
    }

    private async Task AssignManagerScopeAsync(Guid id, int unit)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var user = await db.UserAccounts.SingleAsync(u => u.Id == id);
        user.Role = "MANAGER";
        var assignment = await db.UserRoleScopes.FindAsync(id);
        if (assignment is null)
        {
            assignment = new UserRoleScope { UserId = id };
            db.UserRoleScopes.Add(assignment);
        }
        assignment.OrganizationScopes = JsonSerializer.Serialize(
            new[] { new { organizationUnitId = unit, includeChildren = true } });
        await db.SaveChangesAsync();
    }
}
