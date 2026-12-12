using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Evaluations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class TypicalAnalyticsTests
{
    [Theory]
    [InlineData("Q29", "предприятие")]
    [InlineData("Q30", "период")]
    public async Task EvaluationAcceptsTypicalToolClarification(string id, string expectedSubject)
    {
        var judge = new ClarificationTestJudge();
        var result = await RunEvaluationAsync(id, id, judge);

        Assert.Equal(EvaluationStatus.Passed, result.Status);
        Assert.Contains(expectedSubject, result.ActualAnswer);
        Assert.Empty(result.ExecutedSql);
        Assert.Equal(1, judge.Calls);
        Assert.True(judge.NeedsClarification);
    }

    [Theory]
    [InlineData("Q29", "Q03")]
    [InlineData("Q30", "Q01")]
    [InlineData("Q31", "Q01")]
    [InlineData("Q32", "Q27")]
    public async Task EvaluationBlocksMetricBeforeExecution(string id, string toolCase)
    {
        var judge = new ClarificationTestJudge();
        var result = await RunEvaluationAsync(id, toolCase, judge);

        Assert.Equal(EvaluationStatus.Failed, result.Status);
        Assert.Contains("до выполнения запроса", result.Reason);
        Assert.Empty(result.ExecutedSql);
        Assert.Null(result.ActualAnswer);
        Assert.Null(result.JudgeVerdict);
        Assert.Equal(0, judge.Calls);
    }

    [Fact]
    public async Task EvaluationAllowsMetricWhenRequired()
    {
        var judge = new ClarificationTestJudge();
        var result = await RunEvaluationAsync("Q01", "Q01", judge);

        Assert.Equal(EvaluationStatus.Passed, result.Status);
        Assert.Contains("1876", result.ActualAnswer);
        Assert.Single(result.ExecutedSql);
        Assert.Equal(1, judge.Calls);
        Assert.False(judge.NeedsClarification);
    }

    private static async Task<EvaluationResult> RunEvaluationAsync(string id, string toolCase, IJudgeClient judge)
    {
        var (tool, arguments, _) = CallFor(toolCase);
        var model = new ToolChoice(tool, arguments);
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddLogging();
        services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse");
        services.AddEvaluations();
        services.AddSingleton<ILlmClient>(model);
        services.AddSingleton(judge);

        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var scope = container.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IEvaluationRunner>();
        var report = await runner.RunAsync([id], CancellationToken.None);
        Assert.Equal(1, model.Calls);
        return Assert.Single(report.Results);
    }
}

internal sealed class ClarificationTestJudge : IJudgeClient
{
    public string Model => "test";
    public int Calls { get; private set; }
    public bool NeedsClarification { get; private set; }

    public Task<JudgeVerdict> JudgeAsync(string instructions, string input, CancellationToken cancellationToken)
    {
        Calls++;
        using var document = JsonDocument.Parse(input);
        var candidate = document.RootElement.GetProperty("candidate");
        NeedsClarification = candidate.GetProperty("needsClarification").GetBoolean();
        var answer = candidate.GetProperty("answer").GetString();
        string[][] rows = answer?.Contains("1876", StringComparison.Ordinal) == true ? [["1876"]] : [];
        return Task.FromResult(new JudgeVerdict(true, true, "Проверено", rows));
    }
}
