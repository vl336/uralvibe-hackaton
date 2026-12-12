using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    private const string RepairQuestion = "Сколько человек занято в ремонте за 2025 год?";
    private const string TagilHeadcount = "Сколько сотрудников работает в Тагильском металлургическом комбинате?";
    private readonly TestAnswerCache answerCache = new();

    [Theory]
    [InlineData("  СКОЛЬКО  человек занято в ремонте за 2025 год   ")]
    [InlineData("Для презентации: сколько человек занято в ремонте за 2025 год?")]
    [InlineData("Сколько человек занято в ремонте за 2025 год для годового отчёта?")]
    [InlineData("Сколько человек занято в ремонте за 2025 год? Нужно для доклада.")]
    [InlineData("Сколько человек занято в ремонте за 2025 год — для презентации руководству")]
    [InlineData("Мне для подготовки отчета, сколько человек занято в ремонте за 2025 год?")]
    public void AnswerCache_NormalizesOnlyTheFormAndPurpose(string alternative)
    {
        Assert.Equal(QuestionNormalizer.Normalize(RepairQuestion), QuestionNormalizer.Normalize(alternative));
    }

    [Theory]
    [InlineData("для отдела продаж")]
    [InlineData("для подразделения ремонта")]
    [InlineData("для отчёта за 2024 год")]
    [InlineData("в процентах")]
    public void AnswerCache_PreservesMeaningfulFilters(string condition)
    {
        const string question = "Покажи текучесть";
        Assert.NotEqual(QuestionNormalizer.Normalize(question), QuestionNormalizer.Normalize($"{question} {condition}"));
    }

    [Fact]
    public async Task AnswerCache_ReusesTheFirstRunAndCreatesFreshArtifacts()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        const string plan = """{"metric":"internal_plan"}""";
        factory.FakeAgent.RefreshPlan = plan;
        using var owner = CreateAccessClient(userAId);
        var first = await AskAsync(owner, RepairQuestion);
        var sameChat = await AskAsync(owner, "Для отчёта: " + RepairQuestion.ToUpperInvariant(), first);
        var newChat = await AskAsync(owner, RepairQuestion.TrimEnd('?') + " для презентации");

        Assert.Equal(1, factory.FakeAgent.CallCount);
        Assert.Equal(0, factory.FakeQueryRunner.CallCount);
        Assert.False(first.GetProperty("cacheHit").GetBoolean());
        Assert.Equal(first.GetProperty("conversationId").GetGuid(), sameChat.GetProperty("conversationId").GetGuid());
        Assert.NotEqual(first.GetProperty("conversationId").GetGuid(), newChat.GetProperty("conversationId").GetGuid());
        foreach (var property in new[] { "runId", "resultId", "reportId" })
        {
            var ids = new[] { first, sameChat, newChat }.Select(item => item.GetProperty(property).GetString());
            Assert.Equal(3, ids.Distinct().Count());
        }

        var history = await owner.GetFromJsonAsync<ConversationResponse>(
            $"/api/analytics-agent/conversations/{first.GetProperty("conversationId").GetGuid()}");
        Assert.NotNull(history);
        Assert.Equal(2, history.Items.Count);
        Assert.Equal(sameChat.GetProperty("resultId").GetString(), history.Items.Last().ResultId);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var source = first.GetProperty("runId").GetString();
        Assert.Equal(1, answerCache.Writes);
        Assert.Equal(3, await db.ReportSnapshots.CountAsync());
        foreach (var cached in new[] { sameChat, newChat })
        {
            Assert.True(cached.GetProperty("cacheHit").GetBoolean());
            Assert.Equal(0, cached.GetProperty("usage").GetProperty("llmCalls").GetInt32());
            Assert.Equal(0m, cached.GetProperty("usage").GetProperty("cost").GetDecimal());
            var run = await db.AnalyticsRuns.FindAsync(cached.GetProperty("runId").GetString());
            Assert.NotNull(run);
            Assert.True(run.CacheHit);
            Assert.Equal(source, run.CachedFromRunId);
            Assert.Equal("completed", run.Status);
            Assert.Equal(first.GetProperty("answer").GetString(), cached.GetProperty("answer").GetString());
            Assert.Equal(first.GetProperty("executedSql").GetRawText(), cached.GetProperty("executedSql").GetRawText());
            Assert.DoesNotContain("internal_plan", cached.GetRawText());
            var chart = cached.GetProperty("charts")[0];
            var id = chart.GetProperty("id").GetString();
            Assert.NotEqual(first.GetProperty("charts")[0].GetProperty("id").GetString(), id);
            Assert.Equal(1240, chart.GetProperty("data").GetProperty("rows")[0].GetProperty("headcount").GetInt32());
            Assert.Equal(plan, (await db.ResultCharts.SingleAsync(c => c.Id == id)).Sql);
            var reportId = cached.GetProperty("reportId").GetString();
            Assert.Equal(plan, (await db.ReportTemplates.SingleAsync(t => t.ReportId == reportId)).Sql);
        }
    }

    [Fact]
    public async Task AnswerCache_ReusesStandaloneQuestionAfterAnotherQuestion()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        var first = await AskAsync(owner, TagilHeadcount);
        var second = await AskAsync(owner, "Сколько человек работает в ремонтных подразделениях всей компании?", first);
        Assert.False(second.GetProperty("cacheHit").GetBoolean());
        Assert.Empty(factory.FakeAgent.LastHistory);

        var repeated = await AskAsync(owner, "Для отчёта: " + TagilHeadcount.ToUpperInvariant(), second);
        Assert.True(repeated.GetProperty("cacheHit").GetBoolean());
        Assert.Equal(0, repeated.GetProperty("usage").GetProperty("llmCalls").GetInt32());
        Assert.Equal(2, factory.FakeAgent.CallCount);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var run = await db.AnalyticsRuns.FindAsync(repeated.GetProperty("runId").GetString());
        Assert.NotNull(run);
        Assert.Equal(first.GetProperty("runId").GetString(), run.CachedFromRunId);
        Assert.Equal("Q01", run.TypicalQuestionId);
        Assert.Equal("Численность персонала", run.Topic);

        await AskAsync(owner, "А сколько женщин?", repeated);
        Assert.Equal(3, factory.FakeAgent.LastHistory.Count);
        Assert.Equal(TagilHeadcount, factory.FakeAgent.LastHistory[0].Question);
    }

    [Fact]
    public async Task AnswerCache_PreservesClarificationWhenRepeatingStandaloneQuestion()
    {
        using var owner = CreateAccessClient(userAId);
        var clarification = await AskAsync(owner, TagilHeadcount);
        Assert.True(clarification.GetProperty("needsClarification").GetBoolean());

        factory.FakeAgent.ClarifyFirstQuestion = false;
        var otherChat = await AskAsync(owner, TagilHeadcount);
        Assert.False(otherChat.GetProperty("cacheHit").GetBoolean());
        var answer = await AskAsync(owner, TagilHeadcount, clarification);
        Assert.False(answer.GetProperty("cacheHit").GetBoolean());
        Assert.Equal(3, factory.FakeAgent.CallCount);
        Assert.Contains("Уточните период", Assert.Single(factory.FakeAgent.LastHistory).Answer);
        Assert.Equal(2, answerCache.Writes);
    }

    [Fact]
    public async Task AnswerCache_AmbiguousTypicalQuestionKeepsTheYearFromHistory()
    {
        const string turnover = "Покажи текучесть.";
        const string year = "Сколько человек уволилось из ТМК в 2025 году?";
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        var first = await AskAsync(owner, year);
        var firstFollowUp = await AskAsync(owner, turnover, first);
        Assert.Equal(year, Assert.Single(factory.FakeAgent.LastHistory).Question);
        var differentYear = await AskAsync(owner, year.Replace("2025", "2024"), firstFollowUp);
        Assert.False(differentYear.GetProperty("cacheHit").GetBoolean());
        var secondFollowUp = await AskAsync(owner, turnover, differentYear);
        Assert.False(secondFollowUp.GetProperty("cacheHit").GetBoolean());
        Assert.Equal(4, factory.FakeAgent.CallCount);
        Assert.Contains("2024", factory.FakeAgent.LastHistory[^1].Question);
    }

    [Fact]
    public async Task AnswerCache_StandaloneQuestionRespectsScopeAndDataVersion()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        await AssignManagerScopeAsync(userAId, 101);
        await AskAsync(owner, TagilHeadcount);
        await AssignManagerScopeAsync(userAId, 102);
        var anotherScope = await AskAsync(owner, TagilHeadcount);
        Assert.False(anotherScope.GetProperty("cacheHit").GetBoolean());
        Assert.True((await AskAsync(owner, TagilHeadcount)).GetProperty("cacheHit").GetBoolean());

        await using var updated = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IAnalyticsDataVersion>(new NewDataVersion())));
        updated.Services.GetRequiredService<IConfiguration>()["ConnectionStrings:Application"] = sqliteConnection.ConnectionString;
        using var newData = updated.CreateClient();
        newData.DefaultRequestHeaders.Authorization = owner.DefaultRequestHeaders.Authorization;
        var anotherVersion = await AskAsync(newData, TagilHeadcount);
        Assert.False(anotherVersion.GetProperty("cacheHit").GetBoolean());
        Assert.Equal(3, factory.FakeAgent.CallCount);
    }

    [Fact]
    public async Task AnswerCache_DistinguishesFollowUpsForDifferentYears()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        var firstYear = await AskAsync(owner, RepairQuestion);
        var firstService = await AskAsync(owner, "А в обслуживании?", firstYear);
        await AskAsync(owner, "а в обслуживании", firstService);
        var otherChat = await AskAsync(owner, RepairQuestion.ToUpperInvariant());
        await AskAsync(owner, "А в обслуживании?", otherChat);
        Assert.Equal(2, factory.FakeAgent.CallCount);

        var nextYear = await AskAsync(owner, RepairQuestion.Replace("2025", "2024"), firstYear);
        await AskAsync(owner, "А в обслуживании?", nextYear);
        Assert.Equal(4, factory.FakeAgent.CallCount);
        await AskAsync(owner, RepairQuestion.Replace("ремонте", "обслуживании"));
        await AskAsync(owner, "Какая текучесть в ремонте за 2025 год?");
        Assert.Equal(6, factory.FakeAgent.CallCount);
    }

    [Fact]
    public async Task AnswerCache_RepeatKeepsTheOriginalContextBeyondTheHistoryWindow()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        var first = await AskAsync(owner, RepairQuestion);
        for (var month = 1; month < 10; month++)
        {
            await AskAsync(owner, $"А за месяц {month}?", first);
        }

        const string followUp = "А в обслуживании?";
        var original = await AskAsync(owner, followUp, first);
        Assert.False(original.GetProperty("cacheHit").GetBoolean());
        for (var repeat = 0; repeat < 11; repeat++)
        {
            var result = await AskAsync(owner, followUp, first);
            Assert.True(result.GetProperty("cacheHit").GetBoolean());
        }

        var unrelated = await AskAsync(owner, followUp);
        Assert.False(unrelated.GetProperty("cacheHit").GetBoolean());
    }

    [Fact]
    public async Task AnswerCache_IsolatesUsersAndScopesAndRechecksPermissions()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        using var other = CreateAccessClient(userBId);
        await AskAsync(owner, RepairQuestion);
        await AskAsync(other, RepairQuestion);

        await AssignManagerScopeAsync(userAId, 101);
        await AskAsync(owner, RepairQuestion);
        var managerHit = await AskAsync(owner, RepairQuestion);
        Assert.Empty(managerHit.GetProperty("executedSql").EnumerateArray());
        Assert.Equal(3, factory.FakeAgent.CallCount);

        await AssignManagerScopeAsync(userAId, 102);
        await AskAsync(owner, RepairQuestion);
        await SetAccessRoleAsync(userAId, "MEMBER");
        using var denied = await owner.PostAsJsonAsync("/api/analytics-agent/chat", new { question = RepairQuestion });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(4, factory.FakeAgent.CallCount);
    }

    [Fact]
    public async Task AnswerCache_RejectsExpiredAnswersAndChangedDataAfterRestart()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        await AskAsync(owner, RepairQuestion);
        await using var restarted = new TestWebApplicationFactory(sqliteConnection, "Production", answerCache);
        restarted.FakeAgent.ClarifyFirstQuestion = false;
        using var afterRestart = restarted.CreateClient();
        afterRestart.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));
        await AskAsync(afterRestart, RepairQuestion);
        Assert.Equal(0, restarted.FakeAgent.CallCount);

        answerCache.UtcNow += TimeSpan.FromMinutes(59);
        await AskAsync(owner, RepairQuestion);
        Assert.Equal(1, factory.FakeAgent.CallCount);
        answerCache.UtcNow += TimeSpan.FromMinutes(2);
        await AskAsync(owner, RepairQuestion);
        Assert.Equal(2, factory.FakeAgent.CallCount);
        Assert.Equal(2, answerCache.Writes);

        await using var updated = restarted.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IAnalyticsDataVersion>(new NewDataVersion())));
        using var newData = updated.CreateClient();
        newData.DefaultRequestHeaders.Authorization = afterRestart.DefaultRequestHeaders.Authorization;
        await AskAsync(newData, RepairQuestion);
        Assert.Equal(1, restarted.FakeAgent.CallCount);
    }

    [Fact]
    public async Task AnswerCache_DisabledWithoutDistributedStore()
    {
        await using var app = new TestWebApplicationFactory(sqliteConnection, "Production");
        app.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = app.CreateClient();
        owner.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));
        await AskAsync(owner, RepairQuestion);
        await AskAsync(owner, RepairQuestion);
        Assert.Equal(2, app.FakeAgent.CallCount);
    }

    [Fact]
    public async Task AnswerCache_PublishesOnlyAfterSuccessfulCommit()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER reject_draft BEFORE INSERT ON reports
            BEGIN SELECT RAISE(ABORT, 'Ошибка сохранения отчёта'); END;
            """);

        using var failed = await owner.PostAsJsonAsync("/api/analytics-agent/chat", new { question = RepairQuestion });
        Assert.Contains("event: error", await failed.Content.ReadAsStringAsync());
        Assert.False(await db.AnalyticsResults.AnyAsync());
        Assert.Equal(0, answerCache.Writes);

        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER reject_draft");
        await AskAsync(owner, RepairQuestion);
        await AskAsync(owner, RepairQuestion);
        Assert.Equal(2, factory.FakeAgent.CallCount);
        Assert.Equal(1, answerCache.Writes);
    }

    [Fact]
    public async Task AnswerCache_ReplacesCorruptAndUnrelatedEntries()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        using var other = CreateAccessClient(userBId);
        await AskAsync(owner, RepairQuestion);
        var key = Assert.IsType<string>(answerCache.LastKey);
        var payload = Assert.IsType<byte[]>(answerCache.Get(key));
        answerCache.ReadOverride = () => Task.FromResult<byte[]?>("повреждено"u8.ToArray());
        await AskAsync(owner, RepairQuestion);
        answerCache.ReadOverride = () => Task.FromResult<byte[]?>(payload);
        await AskAsync(other, RepairQuestion);
        answerCache.ReadOverride = null;
        await AskAsync(owner, RepairQuestion);
        await AskAsync(other, RepairQuestion);
        Assert.Equal(3, factory.FakeAgent.CallCount);
        Assert.Equal(3, answerCache.Writes);
    }

    [Fact]
    public async Task AnswerCache_UnavailableOriginalRunIsAMiss()
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        await AskAsync(owner, RepairQuestion);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        await db.AnalyticsRuns.ExecuteUpdateAsync(setters => setters.SetProperty(run => run.Status, "failed"));
        await AskAsync(owner, RepairQuestion);
        Assert.Equal(2, factory.FakeAgent.CallCount);
        Assert.False(await db.AnalyticsRuns.AnyAsync(run => run.CacheHit));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnswerCache_RedisFailureDoesNotFailChat(bool onRead)
    {
        var error = new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis недоступен.");
        if (onRead) answerCache.ReadOverride = () => Task.FromException<byte[]?>(error);
        else answerCache.WriteOverride = () => Task.FromException(error);
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);

        await AskAsync(owner, RepairQuestion);
        await AskAsync(owner, RepairQuestion);
        Assert.Equal(2, factory.FakeAgent.CallCount);
        Assert.Equal(onRead ? 0 : 2, answerCache.Writes);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        Assert.Equal(2, await db.AnalyticsRuns.CountAsync(run => run.Status == "completed" && !run.CacheHit));
        Assert.Equal(2, await db.Reports.CountAsync());

        answerCache.ReadOverride = null;
        answerCache.WriteOverride = null;
        await AskAsync(owner, RepairQuestion);
        await AskAsync(owner, RepairQuestion);
        Assert.Equal(3, factory.FakeAgent.CallCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnswerCache_StopsWaitingForUnresponsiveStore(bool onRead)
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        var blocked = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (onRead) answerCache.ReadOverride = () => blocked.Task;
        else answerCache.WriteOverride = () => blocked.Task;
        try
        {
            await AskAsync(owner, RepairQuestion).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Equal(1, factory.FakeAgent.CallCount);
            Assert.Equal(onRead ? 0 : 1, answerCache.Writes);
        }
        finally
        {
            blocked.TrySetResult(null);
        }
    }

    [Fact]
    public async Task AnswerCache_DisabledWhenLifetimeIsZero()
    {
        factory.Services.GetRequiredService<IConfiguration>()["AnalyticsAgent:AnswerCache:Lifetime"] = "00:00:00";
        factory.FakeAgent.ClarifyFirstQuestion = false;
        using var owner = CreateAccessClient(userAId);
        await AskAsync(owner, RepairQuestion);
        await AskAsync(owner, RepairQuestion);
        Assert.Equal(2, factory.FakeAgent.CallCount);
    }

    [Fact]
    public async Task AnswerCache_SkipsClarificationsAndFailures()
    {
        using var owner = CreateAccessClient(userAId);
        await AskAsync(owner, RepairQuestion);
        await AskAsync(owner, RepairQuestion);
        factory.FakeAgent.Fail = true;
        using var response = await owner.PostAsJsonAsync("/api/analytics-agent/chat", new { question = RepairQuestion });
        Assert.Contains("event: error", await response.Content.ReadAsStringAsync());
        Assert.Equal(3, factory.FakeAgent.CallCount);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        Assert.Equal(0, answerCache.Writes);
        Assert.Equal(1, await db.AnalyticsRuns.CountAsync(run => run.Status == "failed"));
    }

    private static Task<JsonElement> AskAsync(HttpClient client, string question, JsonElement? previous = null) =>
        PostChatAndReadCompletedAsync(client, new
        {
            question,
            conversationId = previous?.GetProperty("conversationId").GetGuid()
        });

    private sealed class NewDataVersion : IAnalyticsDataVersion
    {
        public string Current => "new-version";
    }
}
