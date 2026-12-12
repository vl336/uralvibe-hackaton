using System.Net;
using System.Net.Http.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.DTOs.Responses;
using HrAssistant.Features.Usage.DTOs.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    private const string DashboardUrl = "/api/usage/dashboard";

    [Fact]
    public async Task UsageDashboard_RequiresCurrentUnrestrictedHrAccess()
    {
        using var anonymous = factory.CreateClient();
        using var authRequired = await anonymous.GetAsync(DashboardUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, authRequired.StatusCode);
        using var client = CreateAccessClient(userAId);
        Assert.True((await client.GetFromJsonAsync<CurrentUserResponse>("/api/users/me"))?.CanViewUsage);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var hr = await db.AccessRoles.SingleAsync(role => role.Code == "HR");
        hr.DataGrants =
            """[{"sourceKey":"f_hc_month","operation":"read","allowedColumns":["hc"],"allowedMetrics":["headcount"]}]""";
        await db.SaveChangesAsync();
        await AssertDashboardForbiddenAsync(client);
        hr.DataGrants = "[]";
        db.UserRoleScopes.Add(new UserRoleScope
        {
            UserId = userAId,
            OrganizationScopes = """[{"organizationUnitId":101,"includeChildren":true}]"""
        });
        await db.SaveChangesAsync();
        await AssertDashboardForbiddenAsync(client);
        foreach (var role in new[] { "MANAGER", "ADMIN", "MEMBER" })
        {
            await SetAccessRoleAsync(userAId, role);
            await AssertDashboardForbiddenAsync(client);
        }
    }

    [Fact]
    public async Task UsageDashboard_ValidatesDaysAndLeavesUnknownMetricsNull()
    {
        using var client = CreateAccessClient(userAId);
        foreach (var days in new[] { 0, 366 })
        {
            using var invalid = await client.GetAsync($"{DashboardUrl}?days={days}");
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }

        var empty = await DashboardAsync(client);
        Assert.Equal(30, empty.Days);
        Assert.Equal(0, empty.Questions);
        Assert.Empty(empty.Topics);
        Assert.Null(empty.Latency.All.P50Ms);
        Assert.Null(empty.Latency.Typical.P95Ms);
        Assert.Null(empty.Cost);
        Assert.Null(empty.CostUnit);
        Assert.Null(empty.Quality.Coverage);
        Assert.Null(empty.Quality.Accuracy);
    }

    [Fact]
    public async Task UsageDashboard_ClassifiesFollowUpsWithoutDisclosingMessages()
    {
        using var client = CreateAccessClient(userAId);
        var first = await PostChatAndReadCompletedAsync(client, new { question = "Сколько сотрудников в ремонте?" });
        var conversationId = first.GetProperty("conversationId").GetGuid();
        await PostChatAndReadCompletedAsync(client, new { conversationId, question = "А в обслуживании?" });
        await PostChatAndReadCompletedAsync(client, new { conversationId, question = "Какие оклады по подразделениям?" });
        await PostChatAndReadCompletedAsync(client, new { conversationId, question = "Покажи по грейдам" });
        var dashboard = await DashboardAsync(client);

        Assert.Equal(4, dashboard.Questions);
        Assert.Equal(1, dashboard.Clarifications);
        Assert.Equal(3, dashboard.Completed);
        Assert.Equal(3, dashboard.Quality.Eligible);
        Assert.Equal(new UsageTopic("Численность персонала", 2), dashboard.Topics.First());
        Assert.Contains(new UsageTopic("Оплата труда", 1), dashboard.Topics);
        Assert.Contains(new UsageTopic("Грейды", 1), dashboard.Topics);

        var json = await client.GetStringAsync(DashboardUrl);
        Assert.DoesNotContain("ремонте", json);
        Assert.DoesNotContain("headcount", json);
        Assert.DoesNotContain(conversationId.ToString(), json);
        Assert.DoesNotContain("SELECT", json);
    }

    [Fact]
    public async Task UsageDashboard_CountsCachedQuestionsWithTheOriginalVerdictAndNoExtraCalls()
    {
        using var client = CreateAccessClient(userAId);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var conversation = new Conversation { Id = Guid.NewGuid(), OwnerId = userAId, UpdatedAt = DateTimeOffset.UtcNow };
        db.Conversations.Add(conversation);
        var initial = SampleRun(conversation.Id, "first", 3000);
        initial.LlmCalls = 3;
        initial.JudgeCalls = 1;
        initial.IsCorrect = false;
        initial.InputTokens = 55;
        initial.OutputTokens = 20;
        initial.Cost = 2.5m;
        initial.CostUnit = "RUB";
        var second = SampleRun(conversation.Id, "second", 100, initial.Id);
        var third = SampleRun(conversation.Id, "third", 500, initial.Id);
        var another = SampleRun(conversation.Id, "another", 1000);
        another.TypicalQuestionId = null;
        another.JudgeCalls = 1;
        another.IsCorrect = true;
        var failed = SampleRun(conversation.Id, "failure", 800);
        failed.Status = "failed";
        failed.LlmCalls = 1;
        db.AnalyticsRuns.AddRange(initial, second, third, another, failed);
        await db.SaveChangesAsync();

        var dashboard = await DashboardAsync(client);
        Assert.Equal(5, dashboard.Questions);
        Assert.Equal(5, Assert.Single(dashboard.Topics).Questions);
        Assert.Equal(4, dashboard.Completed);
        Assert.Equal(1, dashboard.Failed);
        Assert.Equal(2, dashboard.CacheHits);
        Assert.Equal(4, dashboard.LlmCalls);
        Assert.Equal(2, dashboard.JudgeCalls);
        Assert.Equal(55, dashboard.InputTokens);
        Assert.Equal(20, dashboard.OutputTokens);
        Assert.Equal(2.5m, dashboard.Cost);
        Assert.Equal("RUB", dashboard.CostUnit);
        Assert.Equal(1, dashboard.PricedQuestions);
        Assert.Equal(750, dashboard.Latency.All.P50Ms);
        Assert.Equal(500, dashboard.Latency.Typical.P50Ms);
        Assert.Equal(2750, dashboard.Latency.Typical.P95Ms);
        Assert.Equal(new UsageQuality(4, 4, 1, 3, 0, 0, 0.25, 1), dashboard.Quality);

        initial.StartedAt = DateTimeOffset.UtcNow.AddDays(-31);
        await db.SaveChangesAsync();
        var narrowed = await DashboardAsync(client);
        Assert.Equal(3, narrowed.Quality.Evaluated);
        Assert.Equal(2, narrowed.Quality.Incorrect);
        Assert.Equal(1, narrowed.JudgeCalls);
        Assert.Null(narrowed.Cost);
    }

    private static AnalyticsRun SampleRun(Guid conversationId, string id, long duration, string? source = null) =>
        new()
        {
            Id = id, ConversationId = conversationId, Status = "completed", Topic = "Грейды",
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-1), FinishedAt = DateTimeOffset.UtcNow,
            TypicalQuestionId = "grades", DurationMs = duration, CacheHit = source != null, CachedFromRunId = source
        };

    private static async Task AssertDashboardForbiddenAsync(HttpClient client)
    {
        Assert.False((await client.GetFromJsonAsync<CurrentUserResponse>("/api/users/me"))?.CanViewUsage);
        using var response = await client.GetAsync(DashboardUrl);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<UsageDashboardResponse> DashboardAsync(HttpClient client)
    {
        var result = await client.GetFromJsonAsync<UsageDashboardResponse>(DashboardUrl);
        Assert.NotNull(result);
        return result;
    }
}
