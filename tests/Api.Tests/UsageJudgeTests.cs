using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Usage.Configs;
using HrAssistant.Features.Usage.DTOs.Responses;
using HrAssistant.Features.Usage.Repositories;
using HrAssistant.Features.Usage.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public async Task UsageJudge_ScoresOneOriginalAndReusesItsVerdictForRepeats(
        bool intent, bool meaning, bool expected)
    {
        using var owner = CreateAccessClient(userAId);
        var result = await CompleteChartAsync(owner);
        var id = result.GetProperty("runId").GetString();
        var conversation = result.GetProperty("conversationId").GetGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        db.AnalyticsRuns.AddRange(SampleRun(conversation, "repeat", 35, id), SampleRun(conversation, "again", 28, id));
        await db.SaveChangesAsync();

        var judge = new TestUsageJudge(intent, meaning);
        var processor = CreateUsageJudge(db, judge);
        Assert.True(await processor.EvaluateNextAsync(default));
        Assert.False(await processor.EvaluateNextAsync(default));
        Assert.Equal(1, judge.Calls);
        using var input = JsonDocument.Parse(judge.LastInput);
        Assert.Equal("За 2025 год", input.RootElement.GetProperty("question").GetString());
        Assert.Equal("Численность по месяцам", input.RootElement.GetProperty("context")[0].GetProperty("question").GetString());
        Assert.Contains("1240", input.RootElement.GetProperty("answer").GetString());
        Assert.DoesNotContain("SELECT", judge.LastInput);
        Assert.DoesNotContain(userAId.ToString(), judge.LastInput);

        var stored = await db.AnalyticsRuns.AsNoTracking().SingleAsync(run => run.Id == id);
        Assert.Equal(expected, stored.IsCorrect);
        Assert.Equal(1, stored.JudgeCalls);
        Assert.NotNull(stored.JudgeFinishedAt);
        var dashboard = await DashboardAsync(owner);
        Assert.Equal(1, dashboard.JudgeCalls);
        Assert.Equal(3, dashboard.Quality.Evaluated);
        Assert.Equal(expected ? 3 : 0, dashboard.Quality.Correct);
        Assert.Equal(expected ? 0 : 3, dashboard.Quality.Incorrect);
        Assert.Equal(1, dashboard.Quality.Coverage);
    }

    [Fact]
    public async Task UsageJudge_RejectsHistoryFromADifferentScopeBeforeCallingTheModel()
    {
        using var owner = CreateAccessClient(userAId);
        await CompleteChartAsync(owner);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var first = await db.ConversationEntries.Include(entry => entry.Result).SingleAsync(entry => entry.Position == 1);
        first.Result.AccessScope = null;
        await db.SaveChangesAsync();

        var judge = new TestUsageJudge(true, true);
        Assert.False(await CreateUsageJudge(db, judge).EvaluateNextAsync(default));
        Assert.Equal(0, judge.Calls);
    }

    [Fact]
    public async Task UsageJudge_PreservesUnknownQualityOnFailureAndHonorsDailyLimit()
    {
        using var owner = CreateAccessClient(userAId);
        await CompleteChartAsync(owner);
        var initial = await AskAsync(owner, "Численность по месяцам");
        var second = await AskAsync(owner, "За 2024 год", initial);
        Assert.False(second.GetProperty("cacheHit").GetBoolean());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var judge = new TestUsageJudge(true, true) { Fail = true };
        var processor = CreateUsageJudge(db, judge, dailyLimit: 1);

        Assert.True(await processor.EvaluateNextAsync(default));
        Assert.False(await processor.EvaluateNextAsync(default));
        Assert.Equal(1, judge.Calls);
        var dashboard = await DashboardAsync(owner);
        Assert.Equal(1, dashboard.JudgeCalls);
        Assert.Equal(new UsageQuality(2, 0, 0, 0, 1, 1, null, 0), dashboard.Quality);

        judge.Fail = false;
        Assert.True(await CreateUsageJudge(db, judge).EvaluateNextAsync(default));
        var after = await DashboardAsync(owner);
        Assert.Equal(new UsageQuality(2, 1, 1, 0, 0, 1, 1, 0.5), after.Quality);
        Assert.Equal(2, judge.Calls);
    }

    private static AnswerQualityService CreateUsageJudge(HrAssistantDbContext db, IJudgeClient judge, int dailyLimit = 5) =>
        new(new JudgmentRepository(db), judge, TimeProvider.System,
            Options.Create(new UsageJudgeConfig { MaxCallsPerDay = dailyLimit }), NullLogger<AnswerQualityService>.Instance);
}

internal sealed class TestUsageJudge(bool intent, bool meaning) : IJudgeClient
{
    public string Model => "test";
    public bool Fail { get; set; }
    public int Calls { get; private set; }
    public string LastInput { get; private set; } = "";

    public Task<JudgeVerdict> JudgeAsync(string instructions, string input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Calls++;
        LastInput = input;
        return Fail
            ? throw new TimeoutException()
            : Task.FromResult(new JudgeVerdict(intent, meaning, "Проверка", []));
    }
}
