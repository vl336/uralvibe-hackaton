using System.Diagnostics;
using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Common.Telemetry;
using HrAssistant.Features.Evaluations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI.Chat;
using Xunit;

namespace Api.Tests;

public sealed class AnswerMeterTests
{
    [Theory]
    [InlineData(true, "2", "4", null, "0.0006")]
    [InlineData(true, null, null, null, null)]
    [InlineData(false, "2", "4", null, null)]
    [InlineData(false, null, null, "0.25", "0.50")]
    public async Task ActualModelCallsAreCountedOncePerRound(bool includeUsage, string? input, string? output,
        string? flat, string? expectedCost)
    {
        await using var mock = await StartModel(includeUsage);
        await using var app = BuildServices(mock.Urls.Single(), input, output, flat);
        await using var scope = app.CreateAsyncScope();
        var agent = scope.ServiceProvider.GetRequiredService<IAiAgent>();
        var meter = scope.ServiceProvider.GetRequiredService<IAnswerUsage>();
        await agent.AskAsync("Что такое численность?", CancellationToken.None);
        var usage = meter.Snapshot();
        Assert.Equal(2, usage.LlmCalls);
        Assert.Equal(includeUsage ? 200 : (int?)null, usage.InputTokens);
        Assert.Equal(includeUsage ? 50 : (int?)null, usage.OutputTokens);
        Assert.Equal(expectedCost is null ? null : decimal.Parse(expectedCost, System.Globalization.CultureInfo.InvariantCulture), usage.Cost);
        Assert.Null(usage.WithinBudget);
        meter.Reset();
        Assert.Equal(0, meter.Snapshot().LlmCalls);
        Assert.Equal(0m, meter.Snapshot().Cost);
    }

    [Fact]
    public async Task ProviderRetryCountsAsAnotherCallWithoutInventingTokenUsage()
    {
        await using var mock = await StartModel(true, retryFirst: true);
        await using var app = BuildServices(mock.Urls.Single(), null, null, "0.1");
        await using var scope = app.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IAiAgent>().AskAsync("Численность?", CancellationToken.None);
        var usage = scope.ServiceProvider.GetRequiredService<IAnswerUsage>().Snapshot();
        Assert.Equal(3, usage.LlmCalls);
        Assert.Equal(0.3m, usage.Cost);
        Assert.Null(usage.InputTokens);
        Assert.Null(usage.OutputTokens);
    }

    [Fact]
    public async Task BudgetStopsSecondRequestBeforeItReachesTheModel()
    {
        await using var mock = await StartModel(true);
        await using var app = BuildServices(mock.Urls.Single(), null, null, "0.25", "0.30");
        await using var scope = app.CreateAsyncScope();
        var agent = scope.ServiceProvider.GetRequiredService<IAiAgent>();
        var error = await Assert.ThrowsAsync<AgentException>(() => agent.AskAsync("Численность?", CancellationToken.None));
        Assert.Equal(429, error.StatusCode);
        var usage = scope.ServiceProvider.GetRequiredService<IAnswerUsage>().Snapshot();
        Assert.Equal(1, usage.LlmCalls);
        Assert.Equal(0.25m, usage.Cost);
    }

    [Theory]
    [InlineData(null, "0", 0)]
    [InlineData("0.25", "1", 75)]
    public async Task ZeroTokenRatesAllowRetriesWithoutTokenCounts(string? flat, string limit, int cents)
    {
        await using var mock = await StartModel(false, retryFirst: true);
        await using var app = BuildServices(mock.Urls.Single(), "0", "0", flat, limit);
        await using var scope = app.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IAiAgent>().AskAsync("Численность?", CancellationToken.None);
        var usage = scope.ServiceProvider.GetRequiredService<IAnswerUsage>().Snapshot();
        Assert.Equal(3, usage.LlmCalls);
        Assert.Null(usage.InputTokens);
        Assert.Null(usage.OutputTokens);
        Assert.Equal(cents / 100m, usage.Cost);
        Assert.True(usage.WithinBudget);
    }

    [Fact]
    public async Task GenerationTraceKeepsLastUsageIncludingCachedInputWhenStreamFails()
    {
        const string summary = """
            {"id":"chatcmpl-demo","object":"chat.completion.chunk","created":1,"model":"test","choices":[],
            "usage":{"prompt_tokens":120,"prompt_tokens_details":{"cached_tokens":40},"completion_tokens":30,"total_tokens":150}}
            """;
        var extra = "data: " + summary.ReplaceLineEndings("") + "\n\ndata: invalid-json\n\n";
        await using var mock = await StartModel(true, extraEvents: extra);
        await using var app = BuildServices(mock.Urls.Single(), null, null, null);
        await using var scope = app.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<ILlmClient>();
        var parent = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);
        Activity? generation = null;
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == AgentTrace.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> options) => options.Parent.TraceId == parent.TraceId
                ? ActivitySamplingResult.AllDataAndRecorded : ActivitySamplingResult.None,
            ActivityStopped = activity =>
            {
                if (activity.TraceId == parent.TraceId && activity.OperationName == "openai.chat") generation = activity;
            }
        };
        ActivitySource.AddActivityListener(listener);

        var stream = client.StreamAsync([ChatMessage.CreateUserMessage("Численность?")], [], parent, CancellationToken.None);
        await Assert.ThrowsAsync<AgentException>(() => stream.ToArrayAsync().AsTask());

        Assert.NotNull(generation);
        Assert.Equal(120, generation.GetTagItem("gen_ai.usage.input_tokens"));
        Assert.Equal(40, generation.GetTagItem("gen_ai.usage.cache_read.input_tokens"));
        Assert.Equal(30, generation.GetTagItem("gen_ai.usage.output_tokens"));
    }

    [Fact]
    public async Task StreamFailurePreservesTheLatestCumulativeTokenCounts()
    {
        const string summary = """
            {"id":"chatcmpl-demo","object":"chat.completion.chunk","created":1,"model":"test","choices":[],
            "usage":{"prompt_tokens":120,"completion_tokens":30,"total_tokens":150}}
            """;
        var extra = "data: " + summary.ReplaceLineEndings("") + "\n\ndata: invalid-json\n\n";
        await using var mock = await StartModel(true, extraEvents: extra);
        await using var app = BuildServices(mock.Urls.Single(), "2", "4", null);
        await using var scope = app.CreateAsyncScope();
        var agent = scope.ServiceProvider.GetRequiredService<IAiAgent>();
        await Assert.ThrowsAsync<AgentException>(() => agent.AskAsync("Численность?", CancellationToken.None));
        var usage = scope.ServiceProvider.GetRequiredService<IAnswerUsage>().Snapshot();
        Assert.Equal(1, usage.LlmCalls);
        Assert.Equal(120, usage.InputTokens);
        Assert.Equal(30, usage.OutputTokens);
        Assert.Equal(0.00036m, usage.Cost);
    }

    [Theory]
    [InlineData(null, EvaluationStatus.Passed)]
    [InlineData("1", EvaluationStatus.Error)]
    public async Task UnknownFinalCostRequiresVerificationOnlyWithABudget(string? limit, EvaluationStatus status)
    {
        await using var mock = await StartModel(true, omitFinalUsage: true);
        await using var app = BuildServices(mock.Urls.Single(), "2", "4", null, limit);
        await using var scope = app.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IEvaluationRunner>();
        var report = await runner.RunAsync(["Q30"], CancellationToken.None);
        var result = Assert.Single(report.Results);
        Assert.Equal(status, result.Status);
        Assert.True(result.JudgeVerdict?.MeaningMatches);
        Assert.Equal(2, result.Usage?.LlmCalls);
        Assert.Null(result.Usage?.Cost);
        Assert.Null(result.Usage?.WithinBudget);
        if (limit is not null)
        {
            Assert.Contains("Не удалось проверить лимит", result.Reason);
        }
    }

    [Fact]
    public async Task NormalizedReferenceQuestionMapsToItsIdWithoutModelCalls()
    {
        await using var app = BuildServices("http://127.0.0.1:1", null, null, null);
        var reference = app.GetRequiredService<ITypicalQuestions>();
        Assert.Equal("Q01", reference.FindId("СКОЛЬКО сотрудников работает в Тагильском металлургическом комбинате"));
        Assert.Null(reference.FindId("Сколько сотрудников работает в отделе разработки?"));
    }

    [Fact]
    public async Task StandaloneQuestionsOnlyIncludeKnownDataRequests()
    {
        await using var app = BuildServices("http://127.0.0.1:1", null, null, null);
        var reference = app.GetRequiredService<ITypicalQuestions>();
        Assert.All(Enumerable.Range(1, 28), number => Assert.True(reference.IsStandalone($"Q{number:D2}")));
        Assert.All(Enumerable.Range(29, 4), number => Assert.False(reference.IsStandalone($"Q{number:D2}")));
        Assert.False(reference.IsStandalone("unknown"));
        Assert.False(reference.IsStandalone(null));
    }

    private static ServiceProvider BuildServices(string address, string? input, string? output,
        string? flat, string? limit = null)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AnalyticsAgent:BaseUrl"] = address + "/v1",
            ["AnalyticsAgent:OpenAIApiKey"] = "mock",
            ["AnalyticsAgent:Pricing:InputPerMillion"] = input,
            ["AnalyticsAgent:Pricing:OutputPerMillion"] = output,
            ["AnalyticsAgent:Pricing:PerCall"] = flat,
            ["AnalyticsAgent:Pricing:LimitPerQuestion"] = limit,
            ["AnalyticsAgent:Pricing:Unit"] = "test"
        }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddLogging();
        services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse").AddTypicalQuestions().AddEvaluations();
        services.AddSingleton<IJudgeClient>(new PassingJudge());
        services.AddSingleton<IAnalyticsAccessProvider>(new FixedAnalyticsAccess(AnalyticsAccess.Company));
        return services.BuildServiceProvider(validateScopes: true);
    }

    private sealed class PassingJudge : IJudgeClient
    {
        public string Model => "test";

        public Task<JudgeVerdict> JudgeAsync(string instructions, string input, CancellationToken cancellationToken) =>
            Task.FromResult(new JudgeVerdict(true, true, "Ответ принят.", []));
    }

    private static async Task<WebApplication> StartModel(
        bool includeUsage, bool retryFirst = false, bool omitFinalUsage = false, string extraEvents = "")
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        var calls = 0;
        app.MapPost("/v1/chat/completions", async (HttpContext http) =>
        {
            await http.Request.Body.CopyToAsync(Stream.Null);
            var call = Interlocked.Increment(ref calls);
            if (retryFirst && call == 1)
            {
                http.Response.StatusCode = 429;
                http.Response.Headers["retry-after-ms"] = "10";
                return;
            }
            var first = call == (retryFirst ? 2 : 1);
            object delta = first ? new
            {
                role = "assistant",
                tool_calls = new[] { new { index = 0, id = "tool_1", type = "function",
                    function = new { name = "get_sql_instructions", arguments = "{}" } } }
            } : new { role = "assistant", content = "Ответ" };
            var chunk = JsonSerializer.Serialize(new
            {
                id = "chatcmpl-demo", @object = "chat.completion.chunk", created = 1, model = "test",
                choices = new[] { new { index = 0, delta, finish_reason = first ? "tool_calls" : "stop" } },
                usage = includeUsage && (first || !omitFinalUsage)
                    ? new { prompt_tokens = 100, completion_tokens = 25, total_tokens = 125 } : null
            });
            http.Response.ContentType = "text/event-stream";
            await http.Response.WriteAsync($"data: {chunk}\n\n{extraEvents}data: [DONE]\n\n");
        });
        await app.StartAsync();
        return app;
    }
}
