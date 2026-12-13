using System.Net;
using System.Net.Http.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Usage.DTOs.Responses;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task PersonalUsage_OnlyCountsCurrentUsersRunsAndUsesLocalCalendarDays()
    {
        const string url = "/api/usage/me?timeZone=Asia%2FYekaterinburg";
        using var anonymous = factory.CreateClient();
        using var unauthorized = await anonymous.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        await SetAccessRoleAsync(userAId, "MEMBER");
        using var client = CreateAccessClient(userAId);
        using var invalidZone = await client.GetAsync("/api/usage/me?timeZone=unknown");
        Assert.Equal(HttpStatusCode.BadRequest, invalidZone.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var now = DateTimeOffset.UtcNow;
        var localMidnightCrossing = new DateTimeOffset(now.UtcDateTime.Date.AddDays(-2).AddHours(21), TimeSpan.Zero);
        var mine = new Conversation { Id = Guid.NewGuid(), OwnerId = userAId, UpdatedAt = now, DeletedAt = now };
        var theirs = new Conversation { Id = Guid.NewGuid(), OwnerId = userBId, UpdatedAt = now };
        db.Conversations.AddRange(mine, theirs);

        var current = SampleRun(mine.Id, "current", 300);
        current.StartedAt = localMidnightCrossing;
        current.InputTokens = 55;
        current.OutputTokens = 20;
        var cached = SampleRun(mine.Id, "cached", 30, current.Id);
        cached.StartedAt = localMidnightCrossing;
        var older = SampleRun(mine.Id, "older", 300);
        older.StartedAt = now.AddMonths(-13);
        older.InputTokens = 12;
        var otherUser = SampleRun(theirs.Id, "private", 300);
        otherUser.StartedAt = localMidnightCrossing;
        otherUser.InputTokens = 5000;
        var failed = SampleRun(mine.Id, "failed", 300);
        failed.Status = "failed";
        failed.InputTokens = 40;
        db.AnalyticsRuns.AddRange(current, cached, older, otherUser, failed);
        await db.SaveChangesAsync();

        var activity = await client.GetFromJsonAsync<PersonalUsageResponse>(url);
        Assert.NotNull(activity);
        Assert.Equal(3, activity.TotalRequests);
        Assert.Equal(87, activity.TotalTokens);
        Assert.Equal(new PersonalUsageDay(
            DateOnly.FromDateTime(localMidnightCrossing.AddHours(5).DateTime), 2, 75), Assert.Single(activity.Days));
    }
}
